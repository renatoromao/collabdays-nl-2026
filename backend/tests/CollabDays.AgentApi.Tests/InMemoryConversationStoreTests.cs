using CollabDays.AgentApi.Agents;
using CollabDays.AgentApi.Configuration;
using CollabDays.AgentApi.Conversations;
using Microsoft.Agents.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CollabDays.AgentApi.Tests;

public class InMemoryConversationStoreTests
{
    private static readonly AIAgent Agent = AgentFactory.CreateAsync(
        new FoundrySettings { Mode = AgentBackendMode.Offline, MsLearnMcpEnabled = false },
        NullLoggerFactory.Instance).GetAwaiter().GetResult();

    private static async Task<AgentSession> NewSessionAsync() => await Agent.CreateSessionAsync();

    [Fact]
    public async Task Create_AssignsUniqueRetrievableIds()
    {
        var store = new InMemoryConversationStore();

        var first = store.Create(await NewSessionAsync());
        var second = store.Create(await NewSessionAsync());

        Assert.NotEqual(first.Id, second.Id);
        Assert.True(store.TryGet(first.Id, out var found));
        Assert.Same(first, found);
        Assert.Equal(2, store.Count);
    }

    [Fact]
    public async Task GetOrAdd_AdoptsProvidedId_AndReusesExisting()
    {
        var store = new InMemoryConversationStore();

        var first = store.GetOrAdd("demo-id", await NewSessionAsync());
        var second = store.GetOrAdd("demo-id", await NewSessionAsync());

        Assert.Equal("demo-id", first.Id);
        Assert.Same(first, second);
        Assert.Equal(1, store.Count);
    }

    [Fact]
    public async Task PrunesOldestConversation_WhenOverCapacity()
    {
        var store = new InMemoryConversationStore(maxConversations: 2);

        var oldest = store.Create(await NewSessionAsync());
        Thread.Sleep(10); // ensure distinct LastActivityUtc timestamps
        var middle = store.Create(await NewSessionAsync());
        Thread.Sleep(10);
        var newest = store.Create(await NewSessionAsync());

        Assert.Equal(2, store.Count);
        Assert.False(store.TryGet(oldest.Id, out _));
        Assert.True(store.TryGet(middle.Id, out _));
        Assert.True(store.TryGet(newest.Id, out _));
    }
}
