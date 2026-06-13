namespace CollabDays.AgentApi.Configuration;

public enum AgentBackendMode
{
    /// <summary>Scripted local model — no Azure connection required. Used for local dev and as a stage fallback.</summary>
    Offline,

    /// <summary>Model deployment hosted in Microsoft Foundry (Azure AI Foundry).</summary>
    Foundry,
}

public sealed record FoundrySettings
{
    public const string DefaultMsLearnMcpEndpoint = "https://learn.microsoft.com/api/mcp";

    public AgentBackendMode Mode { get; init; }
    public string? ProjectEndpoint { get; init; }
    public string ModelDeploymentName { get; init; } = "offline-demo";
    public string? ApiKey { get; init; }

    /// <summary>Connect the agent to the Microsoft Learn MCP server (docs search tools).</summary>
    public bool MsLearnMcpEnabled { get; init; } = true;

    public string MsLearnMcpEndpoint { get; init; } = DefaultMsLearnMcpEndpoint;

    public static FoundrySettings Load(IConfiguration configuration)
    {
        var offline = configuration.GetValue("FOUNDRY_OFFLINE", false);
        var endpoint = configuration["FOUNDRY_PROJECT_ENDPOINT"];
        var deployment = configuration["FOUNDRY_MODEL_DEPLOYMENT_NAME"];
        var apiKey = configuration["FOUNDRY_API_KEY"];
        var mcpEnabled = configuration.GetValue("MSLEARN_MCP_ENABLED", true);
        var mcpEndpoint = configuration["MSLEARN_MCP_ENDPOINT"] ?? DefaultMsLearnMcpEndpoint;

        if (offline || string.IsNullOrWhiteSpace(endpoint))
        {
            return new FoundrySettings
            {
                Mode = AgentBackendMode.Offline,
                MsLearnMcpEnabled = mcpEnabled,
                MsLearnMcpEndpoint = mcpEndpoint,
            };
        }

        if (string.IsNullOrWhiteSpace(deployment))
        {
            throw new InvalidOperationException(
                "FOUNDRY_MODEL_DEPLOYMENT_NAME is required when FOUNDRY_PROJECT_ENDPOINT is set.");
        }

        return new FoundrySettings
        {
            Mode = AgentBackendMode.Foundry,
            ProjectEndpoint = NormalizeEndpoint(endpoint),
            ModelDeploymentName = deployment,
            ApiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey,
            MsLearnMcpEnabled = mcpEnabled,
            MsLearnMcpEndpoint = mcpEndpoint,
        };
    }

    /// <summary>
    /// Users often paste the Foundry *project* endpoint
    /// (https://&lt;res&gt;.services.ai.azure.com/api/projects/&lt;name&gt;). That path expects
    /// tokens with the https://ai.azure.com audience and rejects the OpenAI client's
    /// cognitiveservices tokens with a 401. The same host serves /openai/* at its root,
    /// so strip any path and keep just scheme + host.
    /// </summary>
    private static string NormalizeEndpoint(string endpoint)
    {
        if (!Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException(
                $"FOUNDRY_PROJECT_ENDPOINT is not a valid URL: \"{endpoint}\".");
        }

        return uri.GetLeftPart(UriPartial.Authority);
    }
}
