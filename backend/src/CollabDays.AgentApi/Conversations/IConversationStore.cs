using System.Diagnostics.CodeAnalysis;
using Microsoft.Agents.AI;

namespace CollabDays.AgentApi.Conversations;

/// <summary>
/// Demo-grade conversation storage. In-memory today; the interface keeps it swappable
/// for Redis / Cosmos DB later without touching the endpoints.
/// </summary>
public interface IConversationStore
{
    /// <summary>Stores the given session under a freshly generated conversation id.</summary>
    Conversation Create(AgentSession session);

    /// <summary>
    /// Returns the conversation with the given id; if unknown, adopts <paramref name="freshSession"/>
    /// under that same id (so an in-flight chat survives a backend restart mid-demo).
    /// </summary>
    Conversation GetOrAdd(string id, AgentSession freshSession);

    bool TryGet(string id, [NotNullWhen(true)] out Conversation? conversation);

    /// <summary>Marks the conversation as recently used so pruning keeps it around.</summary>
    void Touch(string id);

    int Count { get; }
}
