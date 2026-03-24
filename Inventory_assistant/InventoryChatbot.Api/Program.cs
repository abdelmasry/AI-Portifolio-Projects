using System.Text.Json;
using System.Text.Json.Serialization;
using InventoryChatbot.Api.Configuration;
using InventoryChatbot.Api.Models;
using InventoryChatbot.Api.Services;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Bind chatbot configuration (env vars + appsettings).
var chatbotOptions = ChatbotOptions.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton<IOptions<ChatbotOptions>>(_ => Options.Create(chatbotOptions));

// Configure Serilog for structured JSON logging.
builder.Host.UseSerilog(
    (context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext();
    }
);

// Core services.
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ISessionStore, InMemorySessionStore>();
builder.Services.AddSingleton<ILlmProvider, LlmProvider>();
builder.Services.AddScoped<ChatService>();

builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

app.UseSerilogRequestLogging();

// Respect configured port if provided.
if (chatbotOptions.Port > 0)
{
    app.Urls.Add($"http://0.0.0.0:{chatbotOptions.Port}");
}

app.UseDefaultFiles();
app.UseStaticFiles();

// JSON options matching snake_case contract from the Python service.
var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = null,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
};

app.MapPost(
    "/api/chat",
    async (ChatRequest request, ChatService chatService, HttpContext httpContext) =>
    {
        var response = await chatService.HandleChatAsync(
            request,
            httpContext.TraceIdentifier,
            httpContext.RequestAborted
        );
        return Results.Json(response, jsonOptions);
    }
);

// Streaming endpoint for the existing UI (Server-Sent Events).
app.MapPost(
    "/api/chat/stream",
    async (ChatRequest request, ChatService chatService, HttpContext context) =>
    {
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers.Connection = "keep-alive";
        context.Response.Headers["X-Accel-Buffering"] = "no";
        context.Response.ContentType = "text/event-stream";

        await foreach (
            var evt in chatService.StreamChatAsync(
                request,
                context.TraceIdentifier,
                context.RequestAborted
            )
        )
        {
            var payload = JsonSerializer.Serialize(evt.Data, jsonOptions);
            await context.Response.WriteAsync($"event: {evt.EventName}\n", context.RequestAborted);
            await context.Response.WriteAsync($"data: {payload}\n\n", context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
        }
    }
);

// Fallback to UI.
app.MapFallbackToFile("index.html");

app.Run();

