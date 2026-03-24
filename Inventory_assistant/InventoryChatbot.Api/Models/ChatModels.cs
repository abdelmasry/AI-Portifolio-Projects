using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace InventoryChatbot.Api.Models;

public sealed class ChatContext
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class ChatRequest
{
    [JsonPropertyName("session_id")]
    public string SessionId { get; init; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("context")]
    public ChatContext? Context { get; init; }
}

public sealed class TokenUsage
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; set; }

    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; set; }

    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; set; }
}

public sealed class ChatResponse
{
    [JsonPropertyName("natural_language_answer")]
    public string NaturalLanguageAnswer { get; set; } = string.Empty;

    [JsonPropertyName("sql_query")]
    public string SqlQuery { get; set; } = string.Empty;

    [JsonPropertyName("token_usage")]
    public TokenUsage TokenUsage { get; set; } = new();

    [JsonPropertyName("latency_ms")]
    public int LatencyMs { get; set; }

    [JsonPropertyName("provider")]
    public string Provider { get; set; } = string.Empty;

    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "ok";

    [JsonPropertyName("reasoning_trace")]
    public string ReasoningTrace { get; set; } = string.Empty;
}

