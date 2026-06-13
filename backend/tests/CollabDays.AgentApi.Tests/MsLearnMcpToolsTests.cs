using CollabDays.AgentApi.Agents;
using CollabDays.AgentApi.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CollabDays.AgentApi.Tests;

public class MsLearnMcpToolsTests
{
    [Fact]
    public async Task TryConnectAsync_WhenDisabled_ReturnsNoTools()
    {
        var settings = new FoundrySettings { Mode = AgentBackendMode.Offline, MsLearnMcpEnabled = false };

        var tools = await MsLearnMcpTools.TryConnectAsync(settings, NullLoggerFactory.Instance);

        Assert.Empty(tools);
    }

    [Fact]
    public async Task TryConnectAsync_UnreachableEndpoint_FallsBackToNoToolsInsteadOfThrowing()
    {
        var settings = new FoundrySettings
        {
            Mode = AgentBackendMode.Offline,
            MsLearnMcpEnabled = true,
            // Port 1 is never listening — connection is refused immediately.
            MsLearnMcpEndpoint = "http://127.0.0.1:1/mcp",
        };

        var tools = await MsLearnMcpTools.TryConnectAsync(settings, NullLoggerFactory.Instance);

        Assert.Empty(tools);
    }
}
