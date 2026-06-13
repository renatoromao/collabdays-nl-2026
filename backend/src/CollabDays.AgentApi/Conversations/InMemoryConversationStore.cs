using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Agents.AI;

namespace CollabDays.AgentApi.Conversations;

public sealed class InMemoryConversationStore(int maxConversations = 256) : IConversationStore
{
    private readonly ConcurrentDictionary<string, Conversation> _conversations = new();

    public int Count => _conversations.Count;

    public Conversation Create(AgentSession session)
    {
        var id = Guid.NewGuid().ToString("N")[..12];
        var conversation = new Conversation(id, session);
        _conversations[id] = conversation;
        PruneIfNeeded();
        return conversation;
    }

    public Conversation GetOrAdd(string id, AgentSession freshSession)
    {
        var conversation = _conversations.GetOrAdd(id, key => new Conversation(key, freshSession));
        PruneIfNeeded();
        return conversation;
    }

    public bool TryGet(string id, [NotNullWhen(true)] out Conversation? conversation)
        => _conversations.TryGetValue(id, out conversation);

    public void Touch(string id)
    {
        if (_conversations.TryGetValue(id, out var conversation))
        {
            conversation.LastActivityUtc = DateTimeOffset.UtcNow;
        }
    }

    private void PruneIfNeeded()
    {
        var excess = _conversations.Count - maxConversations;
        if (excess <= 0)
        {
            return;
        }

        foreach (var stale in _conversations.Values.OrderBy(c => c.LastActivityUtc).Take(excess))
        {
            _conversations.TryRemove(stale.Id, out _);
        }
    }
}
