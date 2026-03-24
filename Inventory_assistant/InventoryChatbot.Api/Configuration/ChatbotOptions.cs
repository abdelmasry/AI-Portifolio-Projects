using System;
using Microsoft.Extensions.Configuration;

namespace InventoryChatbot.Api.Configuration;

public sealed class ChatbotOptions
{
    public string Provider { get; init; } = "openai";

    public string ModelName { get; init; } = "gpt-4o-mini";

    public int Port { get; init; } = 8000;

    public string OpenAiApiKey { get; init; } = string.Empty;

    // Ollama Specifics
    public string OllamaApiEndpoint { get; init; } = "http://localhost:11434/v1";
    public string? OllamaApiKey { get; init; }

    // Azure Specifics
    public string AzureOpenAiEndpoint { get; init; } = string.Empty;
    public string AzureOpenAiApiKey { get; init; } = string.Empty;
    public string AzureOpenAiDeployment { get; init; } = string.Empty;
    public string AzureOpenAiApiVersion { get; init; } = "2024-02-15-preview";

    public static ChatbotOptions FromConfiguration(IConfiguration configuration)
    {
        string GetEnvOrConfig(string envName, string configKey, string defaultValue = "")
        {
            var env = Environment.GetEnvironmentVariable(envName);
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env;
            }

            var cfg = configuration[configKey];
            return string.IsNullOrWhiteSpace(cfg) ? defaultValue : cfg!;
        }

        var provider = GetEnvOrConfig("PROVIDER", "Chatbot:Provider", "openai")
            .Trim()
            .ToLowerInvariant();

        // Default model based on provider if not explicitly set
        string defaultModel = provider == "ollama" ? "llama3.2" : "gpt-4o-mini";

        return new ChatbotOptions
        {
            Provider = provider,
            ModelName = GetEnvOrConfig("MODEL_NAME", "Chatbot:ModelName", defaultModel),
            Port = int.TryParse(GetEnvOrConfig("PORT", "Chatbot:Port", "8000"), out var port)
                ? port
                : 8000,
            
            OpenAiApiKey = GetEnvOrConfig("OPENAI_API_KEY", "Chatbot:OpenAiApiKey"),

            // Ollama Mapping
            OllamaApiEndpoint = GetEnvOrConfig("OLLAMA_API_ENDPOINT", "Chatbot:OllamaApiEndpoint", "http://localhost:11434/v1"),
            OllamaApiKey = GetEnvOrConfig("OLLAMA_API_KEY", "Chatbot:OllamaApiKey", "ollama"),

            // Azure Mapping
            AzureOpenAiEndpoint = GetEnvOrConfig("AZURE_OPENAI_ENDPOINT", "Chatbot:AzureOpenAiEndpoint").TrimEnd('/'),
            AzureOpenAiApiKey = GetEnvOrConfig("AZURE_OPENAI_API_KEY", "Chatbot:AzureOpenAiApiKey"),
            AzureOpenAiDeployment = GetEnvOrConfig("AZURE_OPENAI_DEPLOYMENT", "Chatbot:AzureOpenAiDeployment"),
            AzureOpenAiApiVersion = GetEnvOrConfig("AZURE_OPENAI_API_VERSION", "Chatbot:AzureOpenAiApiVersion", "2024-02-15-preview"),
        };
    }
}