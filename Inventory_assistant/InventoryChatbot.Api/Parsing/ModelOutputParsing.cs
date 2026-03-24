using System;
using System.Text.Json;

namespace InventoryChatbot.Api.Parsing;

public static class ModelOutputParsing
{
    public static (string VisibleContent, string ReasoningTrace) SplitThinkingTags(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return (string.Empty, string.Empty);
        }

        const string openTag = "<thinking>";
        const string closeTag = "</thinking>";

        var visible = new System.Text.StringBuilder();
        var reasoning = new System.Text.StringBuilder();

        var inThinking = false;
        var i = 0;
        var n = text.Length;

        while (i < n)
        {
            if (!inThinking && text.AsSpan(i).StartsWith(openTag.AsSpan(), StringComparison.Ordinal))
            {
                inThinking = true;
                i += openTag.Length;
                continue;
            }

            if (inThinking && text.AsSpan(i).StartsWith(closeTag.AsSpan(), StringComparison.Ordinal))
            {
                inThinking = false;
                i += closeTag.Length;
                continue;
            }

            var ch = text[i];
            if (inThinking)
            {
                reasoning.Append(ch);
            }
            else
            {
                visible.Append(ch);
            }
            i++;
        }

        return (visible.ToString(), reasoning.ToString().Trim());
    }

    public static (string Answer, string Sql) ParseAnswerAndSql(string? text)
    {
        text = text?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return (string.Empty, string.Empty);
        }

        var start = text.IndexOf('{');
        if (start >= 0)
        {
            var depth = 0;
            var end = -1;
            for (var i = start; i < text.Length; i++)
            {
                var ch = text[i];
                if (ch == '{')
                {
                    depth++;
                }
                else if (ch == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        end = i;
                        break;
                    }
                }
            }

            if (end > start)
            {
                var jsonSlice = text[start..(end + 1)];
                try
                {
                    using var doc = JsonDocument.Parse(jsonSlice);
                    var root = doc.RootElement;
                    var answer = root.TryGetProperty("answer", out var answerProp) && answerProp.ValueKind == JsonValueKind.String
                        ? answerProp.GetString() ?? string.Empty
                        : string.Empty;
                    var sql = root.TryGetProperty("sql", out var sqlProp) && sqlProp.ValueKind == JsonValueKind.String
                        ? sqlProp.GetString() ?? string.Empty
                        : string.Empty;

                    if (!string.IsNullOrWhiteSpace(answer) || !string.IsNullOrWhiteSpace(sql))
                    {
                        return (answer.Trim(), sql.Trim());
                    }
                }
                catch (JsonException)
                {
                    // Fall through to regex-like fallback below.
                }
            }
        }

        // Fallback: try to pull SQL out of a ```sql``` code block.
        var sqlBlock = ExtractSqlFromCodeFence(text);
        return (text, sqlBlock);
    }

    private static string ExtractSqlFromCodeFence(string text)
    {
        const string fence = "```";
        var firstFence = text.IndexOf(fence, StringComparison.Ordinal);
        if (firstFence < 0)
        {
            return string.Empty;
        }

        var secondFence = text.IndexOf(fence, firstFence + fence.Length, StringComparison.Ordinal);
        if (secondFence <= firstFence)
        {
            return string.Empty;
        }

        // Skip optional 'sql' language token after first fence.
        var afterFirst = firstFence + fence.Length;
        while (afterFirst < text.Length && char.IsWhiteSpace(text[afterFirst]))
        {
            afterFirst++;
        }

        if (afterFirst + 3 <= text.Length)
        {
            var lang = text.Substring(afterFirst, 3);
            if (lang.Equals("sql", StringComparison.OrdinalIgnoreCase))
            {
                afterFirst += 3;
            }
        }

        while (afterFirst < text.Length && (text[afterFirst] == '\r' || text[afterFirst] == '\n'))
        {
            afterFirst++;
        }

        var code = text.Substring(afterFirst, secondFence - afterFirst);
        return code.Trim();
    }
}

