using CollabDays.AgentApi.Configuration;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace CollabDays.AgentApi.Agents;

/// <summary>
/// Connects to the Microsoft Learn MCP server (public, no auth) and exposes its tools
/// — microsoft_docs_search, microsoft_docs_fetch, … — to the agent. McpClientTool
/// derives from AIFunction, so the tools plug into the agent like any local function
/// and show up in the UI's tool-call cards automatically.
/// </summary>
public static class MsLearnMcpTools
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Best-effort connect: any failure (no network, endpoint down, disabled) returns an
    /// empty list so the demo keeps running with just the local tools.
    /// </summary>
    public static async Task<IList<AITool>> TryConnectAsync(
        FoundrySettings settings, ILoggerFactory loggerFactory, CancellationToken cancellationToken = default)
    {
        var logger = loggerFactory.CreateLogger("CollabDays.MsLearnMcp");

        if (!settings.MsLearnMcpEnabled)
        {
            logger.LogInformation("Microsoft Learn MCP disabled (MSLEARN_MCP_ENABLED=false).");
            return [];
        }

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ConnectTimeout);

            var transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(settings.MsLearnMcpEndpoint),
                Name = "Microsoft Learn",
                ConnectionTimeout = ConnectTimeout,
            }, loggerFactory);

            // The client is intentionally kept alive for the app's lifetime —
            // the returned tools call through it on every invocation.
            var client = await McpClient.CreateAsync(
                transport, loggerFactory: loggerFactory, cancellationToken: timeout.Token);
            var tools = await client.ListToolsAsync(cancellationToken: timeout.Token);

            logger.LogInformation(
                "Connected to Microsoft Learn MCP ({Endpoint}) — {Count} tools: {Names}",
                settings.MsLearnMcpEndpoint, tools.Count, string.Join(", ", tools.Select(t => t.Name)));

            return [.. tools.Cast<AITool>()];
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Could not connect to Microsoft Learn MCP at {Endpoint} — continuing without docs tools. ({Reason})",
                settings.MsLearnMcpEndpoint, ex.Message);
            return [];
        }
    }
}
