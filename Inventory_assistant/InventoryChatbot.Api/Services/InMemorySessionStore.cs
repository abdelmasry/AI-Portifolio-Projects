using System.Collections.Concurrent;
using System.Collections.Generic;
using InventoryChatbot.Api.Models;

namespace InventoryChatbot.Api.Services;

public sealed record ChatHistoryMessage(string Role, string Content);

public interface ISessionStore
{
    IReadOnlyList<ChatHistoryMessage> Get(string sessionId);

    void Append(string sessionId, string role, string content);
}

public sealed class InMemorySessionStore : ISessionStore
{
    private readonly ConcurrentDictionary<string, List<ChatHistoryMessage>> _sessions = new();

    public IReadOnlyList<ChatHistoryMessage> Get(string sessionId)
    {
        var list = _sessions.GetOrAdd(sessionId, _ => new List<ChatHistoryMessage>());
        return list;
    }

    public void Append(string sessionId, string role, string content)
    {
        var list = (List<ChatHistoryMessage>)Get(sessionId);
        list.Add(new ChatHistoryMessage(role, content));
    }
}

