using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using InventoryChatbot.Api.Configuration;
using InventoryChatbot.Api.Models;
using InventoryChatbot.Api.Parsing;
using InventoryChatbot.Api.Prompts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InventoryChatbot.Api.Services;

public sealed record ChatStreamEvent(string EventName, object Data);

public sealed class ChatService
{
    private readonly ChatbotOptions _config;
    private readonly ISessionStore _sessionStore;
    private readonly ILlmProvider _llm;
    private readonly ILogger<ChatService> _logger;
    private readonly string _systemPrompt;
    private readonly int _maxHistoryMessages;

    public ChatService(
        IOptions<ChatbotOptions> config,
        ISessionStore sessionStore,
        ILlmProvider llm,
        ILogger<ChatService> logger
    )
    {
        _config = config.Value;
        _sessionStore = sessionStore;
        _llm = llm;
        _logger = logger;
        _systemPrompt = PromptConstants.BuildSystemPrompt();
        _maxHistoryMessages = 20;
    }

    public async Task<ChatResponse> HandleChatAsync(
        ChatRequest request,
        string? requestId,
        CancellationToken cancellationToken
    )
    {
        var sessionId = request.SessionId ?? string.Empty;
        var userMessage = (request.Message ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(userMessage))
        {
            return new ChatResponse
            {
                NaturalLanguageAnswer = "Please provide a message.",
                SqlQuery = string.Empty,
                Status = "ok",
                Provider = _config.Provider,
                Model = GetEffectiveModelName(),
            };
        }

        // 1. Persist User Message
        _sessionStore.Append(sessionId, "user", userMessage);
        
        // 2. Prepare History (Excluding internal thinking from context to save tokens)
        var history = _sessionStore.Get(sessionId);
        var recentHistory = history
            .Where(m => m.Role != "assistant_thinking") 
            .TakeLast(_maxHistoryMessages)
            .ToList();

        // 3. Execute LLM Call
        var stopwatch = Stopwatch.StartNew();
        var llmResult = await _llm
            .GetChatCompletionAsync(_systemPrompt, recentHistory, cancellationToken)
            .ConfigureAwait(false);
        stopwatch.Stop();

        var rawContent = llmResult.Content;
        var usage = llmResult.Usage;
        var error = llmResult.Error;
        var latencyMs = (int)stopwatch.Elapsed.TotalMilliseconds;

        // 4. Parse output for 'Thinking' blocks and 'SQL' blocks
        var (visibleContent, reasoningTrace) = ModelOutputParsing.SplitThinkingTags(rawContent);

        LogEvent(
            "llm_chat_completion",
            new
            {
                request_id = requestId,
                session_id = sessionId,
                provider = _config.Provider,
                model = GetEffectiveModelName(),
                latency_ms = latencyMs,
                token_usage = usage,
                message = userMessage,
                raw_model_output = rawContent,
                reasoning_trace = reasoningTrace,
                status = string.IsNullOrEmpty(error) ? "ok" : "error",
                error,
            }
        );

        if (!string.IsNullOrEmpty(error))
        {
            _sessionStore.Append(sessionId, "assistant", $"[Error: {error}]");
            return new ChatResponse
            {
                NaturalLanguageAnswer = $"Sorry, the service encountered an error: {error}",
                SqlQuery = string.Empty,
                TokenUsage = usage,
                LatencyMs = latencyMs,
                Provider = _config.Provider,
                Model = GetEffectiveModelName(),
                Status = "error",
            };
        }

        // 5. Extract specific answer and SQL query from the cleaned content
        var (answer, sql) = ModelOutputParsing.ParseAnswerAndSql(visibleContent);
        
        // 6. Persist Assistant responses
        _sessionStore.Append(sessionId, "assistant", visibleContent);
        if (!string.IsNullOrWhiteSpace(reasoningTrace))
        {
            _sessionStore.Append(sessionId, "assistant_thinking", reasoningTrace);
        }

        return new ChatResponse
        {
            NaturalLanguageAnswer = answer,
            SqlQuery = sql,
            TokenUsage = usage,
            LatencyMs = latencyMs,
            Provider = _config.Provider,
            Model = GetEffectiveModelName(),
            Status = "ok",
            ReasoningTrace = reasoningTrace,
        };
    }

    public async IAsyncEnumerable<ChatStreamEvent> StreamChatAsync(
        ChatRequest request,
        string? requestId,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        // Currently wrapping the task-based response.
        // For true token-by-token streaming, ILlmProvider would need an IAsyncEnumerable method.
        var responseTask = HandleChatAsync(request, requestId, cancellationToken)
            .ConfigureAwait(false);

        // 1) Stream high‑level reasoning "phases" immediately so the UI feels alive.
        var loadingStates = new[]
        {
            "🔍 Understanding user request",
            "📊 Inspecting database schema",
            "🧠 Planning joins and filters",
            "🔗 Analyzing data relationships",
            "🎯 Refining search filters",
            "✅ Validating join conditions",
            "⚙️ Generating SQL query",
            "🚀 Optimizing SQL performance"
        };

        foreach (var state in loadingStates)
        {
            yield return new ChatStreamEvent("loading_state", new { state });
        }

        // 2) Wait for the full LLM response while the above states are rendering.
        var response = await responseTask;

        // Hidden: We no longer stream the raw reasoning trace to keep the UI clean
        /*
        if (!string.IsNullOrEmpty(response.ReasoningTrace))
        {
             ...
        }
        */

        // 4) Finally, emit the full structured response (answer + SQL + usage).
        yield return new ChatStreamEvent("final", response);
    }

    private string GetEffectiveModelName()
    {
        if (string.Equals(_config.Provider, "azure", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(_config.AzureOpenAiDeployment))
        {
            return _config.AzureOpenAiDeployment;
        }

        return _config.ModelName;
    }

    private void LogEvent<TState>(string eventName, TState state)
    {
        _logger.LogInformation("{Event} {@State}", eventName, state);
    }
}