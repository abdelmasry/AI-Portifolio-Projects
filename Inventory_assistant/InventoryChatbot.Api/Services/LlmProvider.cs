using System;
using System.Collections.Generic;
using System.ClientModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Azure.AI.OpenAI;
using InventoryChatbot.Api.Configuration;
using InventoryChatbot.Api.Models;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;

namespace InventoryChatbot.Api.Services;

public interface ILlmProvider
{
    Task<(string Content, TokenUsage Usage, string? Error)> GetChatCompletionAsync(
        string systemPrompt,
        IReadOnlyList<ChatHistoryMessage> history,
        CancellationToken cancellationToken = default
    );
}

public sealed class LlmProvider : ILlmProvider
{
    private readonly ChatbotOptions _options;
    private readonly ChatClient _chatClient;

    public LlmProvider(IOptions<ChatbotOptions> options)
    {
        _options = options.Value;

        // Determine Provider and Initialize the corresponding ChatClient
        if (string.Equals(_options.Provider, "azure", StringComparison.OrdinalIgnoreCase))
        {
            ValidateAzureOptions();

            var client = new AzureOpenAIClient(
                new Uri(_options.AzureOpenAiEndpoint!),
                new ApiKeyCredential(_options.AzureOpenAiApiKey!)
            );

            // In Azure, the "model" name is actually the Deployment Name
            _chatClient = client.GetChatClient(_options.AzureOpenAiDeployment);
        }
        else if (string.Equals(_options.Provider, "ollama", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(_options.OllamaApiEndpoint))
                throw new InvalidOperationException("OLLAMA_API_ENDPOINT is not configured.");

            // To use Ollama with the OpenAI SDK, we redirect the Endpoint
            var clientOptions = new OpenAIClientOptions 
            { 
                Endpoint = new Uri(_options.OllamaApiEndpoint) 
            };

            // Ollama ignores the API Key, but the SDK requires a non-empty string to initialize
            var client = new OpenAIClient(
                new ApiKeyCredential(_options.OllamaApiKey ?? "ollama"), 
                clientOptions
            );

            _chatClient = client.GetChatClient(_options.ModelName ?? "llama3.2");
        }
        else
        {
            // Standard OpenAI Cloud
            if (string.IsNullOrWhiteSpace(_options.OpenAiApiKey))
                throw new InvalidOperationException("OPENAI_API_KEY is not configured.");

            var client = new OpenAIClient(new ApiKeyCredential(_options.OpenAiApiKey));
            
            _chatClient = client.GetChatClient(_options.ModelName ?? "gpt-4o-mini");
        }
    }

    public async Task<(string Content, TokenUsage Usage, string? Error)> GetChatCompletionAsync(
        string systemPrompt,
        IReadOnlyList<ChatHistoryMessage> history,
        CancellationToken cancellationToken = default
    )
    {
        // 1. Prepare the message list starting with the System Prompt
        var messages = new List<ChatMessage> { new SystemChatMessage(systemPrompt) };

        // 2. Map your internal ChatHistoryMessage to OpenAI ChatMessage types
        foreach (var message in history)
        {
            string role = message.Role?.ToLowerInvariant() ?? "user";
            
            ChatMessage chatMessage = role switch
            {
                "user" => new UserChatMessage(message.Content),
                "assistant" or "assistant_thinking" => new AssistantChatMessage(message.Content),
                "system" => new SystemChatMessage(message.Content),
                _ => new UserChatMessage(message.Content)
            };
            messages.Add(chatMessage);
        }

        try
        {
            var options = new ChatCompletionOptions 
            { 
                Temperature = 0f // Standard for inventory/data-driven bots to ensure consistency
            };

            // 3. Execute the request using the unified ChatClient
            ClientResult<ChatCompletion> response = await _chatClient.CompleteChatAsync(messages, options, cancellationToken)
                .ConfigureAwait(false);

            ChatCompletion completion = response.Value;

            // 4. Extract text content (handles potential multi-part responses)
            var content = string.Join(Environment.NewLine, completion.Content
                .Where(part => part.Kind == ChatMessageContentPartKind.Text)
                .Select(part => part.Text));

            // 5. Map usage metrics
            var tokenUsage = new TokenUsage
            {
                PromptTokens = completion.Usage?.InputTokenCount ?? 0,
                CompletionTokens = completion.Usage?.OutputTokenCount ?? 0,
                TotalTokens = completion.Usage?.TotalTokenCount ?? 0,
            };

            return (content, tokenUsage, null);
        }
        catch (Exception ex)
        {
            // Log this exception using your preferred logging framework
            return (string.Empty, new TokenUsage(), $"LLM Provider Error: {ex.Message}");
        }
    }

    private void ValidateAzureOptions()
    {
        if (string.IsNullOrWhiteSpace(_options.AzureOpenAiEndpoint)) 
            throw new InvalidOperationException("AZURE_OPENAI_ENDPOINT is not configured.");
        
        if (string.IsNullOrWhiteSpace(_options.AzureOpenAiApiKey)) 
            throw new InvalidOperationException("AZURE_OPENAI_API_KEY is not configured.");
        
        if (string.IsNullOrWhiteSpace(_options.AzureOpenAiDeployment)) 
            throw new InvalidOperationException("AZURE_OPENAI_DEPLOYMENT is not configured.");
    }
}