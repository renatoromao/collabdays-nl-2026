using CollabDays.AgentApi.Agents;
using Xunit;

namespace CollabDays.AgentApi.Tests;

public class DemoToolsTests
{
    [Fact]
    public void GetCurrentDate_ReturnsAmsterdamTime()
    {
        var result = DemoTools.GetCurrentDate();

        Assert.Contains("Europe/Amsterdam", result);
        Assert.Contains(DateTimeOffset.UtcNow.Year.ToString(), result);
    }

    [Theory]
    [InlineData("AI", "Agent Framework")]
    [InlineData("ai", "Agent Framework")]
    [InlineData("Microsoft 365", "Copilot extensibility")]
    [InlineData("m365", "Copilot extensibility")]
    [InlineData("Power Platform", "ALM for Power Platform")]
    [InlineData("Azure", "Azure Container Apps")]
    public void GetSessionInfo_KnownTracks_ReturnBlurb(string track, string expectedFragment)
    {
        var result = DemoTools.GetSessionInfo(track);

        Assert.Contains(expectedFragment, result);
    }

    [Fact]
    public void GetSessionInfo_UnknownTrack_ListsAvailableTracks()
    {
        var result = DemoTools.GetSessionInfo("Quantum Basket Weaving");

        Assert.Contains("Available tracks", result);
        Assert.Contains("AI", result);
        Assert.Contains("Azure", result);
    }
}
