using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CollabDays.AgentApi.Tests;

/// <summary>
/// Boots the real API in offline demo mode — full pipeline, no Azure connection.
/// MCP is disabled too so tests never depend on the network.
/// </summary>
public sealed class OfflineApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder
            .UseSetting("FOUNDRY_OFFLINE", "true")
            .UseSetting("MSLEARN_MCP_ENABLED", "false");
}

public class ChatApiTests(OfflineApiFactory factory) : IClassFixture<OfflineApiFactory>
{
    [Fact]
    public async Task Health_ReportsOfflineMode()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", body.GetProperty("status").GetString());
        Assert.Equal("offline", body.GetProperty("mode").GetString());
    }

    [Fact]
    public async Task ChatNew_ReturnsConversationId()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsync("/chat/new", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("conversationId").GetString()));
    }

    [Fact]
    public async Task Chat_WithoutConversationId_Returns400()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/chat", new { message = "hello" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Chat_WithoutMessage_Returns400()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/chat", new { conversationId = "abc" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Chat_StreamsTokensAndDone()
    {
        var client = factory.CreateClient();
        var conversationId = await NewConversationAsync(client);

        var response = await client.PostAsJsonAsync("/chat", new { conversationId, message = "hello there" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("event: token", body);
        Assert.Contains("event: done", body);
        Assert.Contains("CollabDays", body);
    }

    [Fact]
    public async Task Chat_SessionQuestion_EmitsToolCallAndResultEvents()
    {
        var client = factory.CreateClient();
        var conversationId = await NewConversationAsync(client);

        var response = await client.PostAsJsonAsync(
            "/chat", new { conversationId, message = "What sessions are on the AI track?" });

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("event: tool_call", body);
        Assert.Contains("get_session_info", body);
        Assert.Contains("event: tool_result", body);
        Assert.Contains("Agent Framework", body);
        Assert.Contains("event: done", body);
    }

    [Fact]
    public async Task Chat_RemembersThread_AcrossTurns()
    {
        var client = factory.CreateClient();
        var conversationId = await NewConversationAsync(client);

        var first = await client.PostAsJsonAsync("/chat", new { conversationId, message = "hello" });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        await first.Content.ReadAsStringAsync();

        // Second turn on the same conversation id must reuse the stored thread without error.
        var second = await client.PostAsJsonAsync("/chat", new { conversationId, message = "what's the date today?" });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var body = await second.Content.ReadAsStringAsync();
        Assert.Contains("get_current_date", body);
        Assert.Contains("event: done", body);
    }

    private static async Task<string> NewConversationAsync(HttpClient client)
    {
        var response = await client.PostAsync("/chat/new", null);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("conversationId").GetString()!;
    }
}
