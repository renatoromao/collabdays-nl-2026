using CollabDays.AgentApi.Configuration;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CollabDays.AgentApi.Tests;

public class FoundrySettingsTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(v => v.Key, string? (v) => v.Value))
            .Build();

    [Fact]
    public void Load_WithoutEndpoint_FallsBackToOfflineMode()
    {
        var settings = FoundrySettings.Load(Config());

        Assert.Equal(AgentBackendMode.Offline, settings.Mode);
    }

    [Fact]
    public void Load_WithOfflineFlag_IgnoresEndpoint()
    {
        var settings = FoundrySettings.Load(Config(
            ("FOUNDRY_OFFLINE", "true"),
            ("FOUNDRY_PROJECT_ENDPOINT", "https://res.openai.azure.com"),
            ("FOUNDRY_MODEL_DEPLOYMENT_NAME", "gpt-4o")));

        Assert.Equal(AgentBackendMode.Offline, settings.Mode);
    }

    [Theory]
    // Plain Azure OpenAI endpoint stays as-is (minus trailing slash).
    [InlineData("https://res.openai.azure.com", "https://res.openai.azure.com")]
    [InlineData("https://res.openai.azure.com/", "https://res.openai.azure.com")]
    // A pasted Foundry *project* endpoint must be reduced to the host root —
    // the /api/projects/... path expects a different token audience and 401s
    // against the OpenAI client's cognitiveservices tokens.
    [InlineData(
        "https://res.services.ai.azure.com/api/projects/my-project",
        "https://res.services.ai.azure.com")]
    public void Load_NormalizesEndpointToHostRoot(string configured, string expected)
    {
        var settings = FoundrySettings.Load(Config(
            ("FOUNDRY_PROJECT_ENDPOINT", configured),
            ("FOUNDRY_MODEL_DEPLOYMENT_NAME", "gpt-4o")));

        Assert.Equal(AgentBackendMode.Foundry, settings.Mode);
        Assert.Equal(expected, settings.ProjectEndpoint);
    }

    [Fact]
    public void Load_WithInvalidEndpointUrl_Throws()
    {
        var config = Config(
            ("FOUNDRY_PROJECT_ENDPOINT", "not a url"),
            ("FOUNDRY_MODEL_DEPLOYMENT_NAME", "gpt-4o"));

        Assert.Throws<InvalidOperationException>(() => FoundrySettings.Load(config));
    }

    [Fact]
    public void Load_WithEndpointButNoDeployment_Throws()
    {
        var config = Config(("FOUNDRY_PROJECT_ENDPOINT", "https://res.openai.azure.com"));

        Assert.Throws<InvalidOperationException>(() => FoundrySettings.Load(config));
    }

    [Fact]
    public void Load_MsLearnMcp_DefaultsToEnabledWithPublicEndpoint()
    {
        var settings = FoundrySettings.Load(Config());

        Assert.True(settings.MsLearnMcpEnabled);
        Assert.Equal(FoundrySettings.DefaultMsLearnMcpEndpoint, settings.MsLearnMcpEndpoint);
    }

    [Fact]
    public void Load_MsLearnMcp_CanBeDisabledAndRedirected()
    {
        var settings = FoundrySettings.Load(Config(
            ("MSLEARN_MCP_ENABLED", "false"),
            ("MSLEARN_MCP_ENDPOINT", "https://mirror.example.com/mcp")));

        Assert.False(settings.MsLearnMcpEnabled);
        Assert.Equal("https://mirror.example.com/mcp", settings.MsLearnMcpEndpoint);
    }
}
