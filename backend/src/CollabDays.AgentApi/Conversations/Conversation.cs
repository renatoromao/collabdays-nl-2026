using Microsoft.Agents.AI;

namespace CollabDays.AgentApi.Conversations;

/// <summary>One chat session: an Agent Framework session plus a gate to serialize turns.</summary>
public sealed class Conversation
{
    internal Conversation(string id, AgentSession session)
    {
        Id = id;
        Session = session;
        LastActivityUtc = DateTimeOffset.UtcNow;
    }

    public string Id { get; }

    public AgentSession Session { get; }

    /// <summary>Serializes concurrent turns on the same conversation — sessions are not re-entrant.</summary>
    public SemaphoreSlim Gate { get; } = new(1, 1);

    public DateTimeOffset LastActivityUtc { get; internal set; }
}
