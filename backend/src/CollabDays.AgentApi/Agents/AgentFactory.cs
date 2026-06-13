using Azure;
using Azure.AI.OpenAI;
using Azure.Identity;
using CollabDays.AgentApi.Configuration;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace CollabDays.AgentApi.Agents;

public static class AgentFactory
{
    public const string AgentName = "collabdays-demo-agent";

    private const string Instructions = """
        You are the CollabDays Netherlands 2026 demo assistant, presented live on stage.
        You run on the Microsoft Agent Framework and a model hosted in Microsoft Foundry.

        Style:
        - Be concise, friendly and a little playful — this is a community conference.
        - Answer in markdown. Use code blocks (with a language tag) for code.
        - Keep answers short unless the user asks for depth.

        Tools:
        - Use get_current_date whenever the user asks about today's date or time.
        - Use get_session_info whenever the user asks about the CollabDays agenda,
          sessions, talks or speakers. Pass the track the user mentions (AI,
          Microsoft 365, Power Platform or Azure); default to AI if unclear.
        - After a tool returns, weave its output into a helpful answer rather than
          dumping it verbatim.
        """;

    private const string DocsToolsInstructions = """

        Documentation tools (Microsoft Learn MCP):
        - Use microsoft_docs_search whenever the user asks about Microsoft
          technologies, products, APIs or how-tos. Use microsoft_docs_fetch to read
          a specific page in depth.
        - Base such answers on what the docs return and include the relevant
          learn.microsoft.com links.
        """;

    public static async Task<AIAgent> CreateAsync(
        FoundrySettings settings, ILoggerFactory loggerFactory, CancellationToken cancellationToken = default)
    {
        var chatClient = settings.Mode == AgentBackendMode.Offline
            ? new OfflineDemoChatClient()
            : CreateFoundryChatClient(settings);

        List<AITool> tools =
        [
            AIFunctionFactory.Create(DemoTools.GetCurrentDate, "get_current_date"),
            AIFunctionFactory.Create(DemoTools.GetSessionInfo, "get_session_info"),
        ];

        var docsTools = await MsLearnMcpTools.TryConnectAsync(settings, loggerFactory, cancellationToken);
        tools.AddRange(docsTools);

        // Only advertise the docs tools when the MCP connection actually succeeded,
        // so the model never tries to call tools that aren't registered.
        var instructions = docsTools.Count > 0 ? Instructions + DocsToolsInstructions : Instructions;

        return new ChatClientAgent(
            chatClient,
            instructions: instructions,
            name: AgentName,
            tools: tools,
            loggerFactory: loggerFactory);
    }

    private static IChatClient CreateFoundryChatClient(FoundrySettings settings)
    {
        var endpoint = new Uri(settings.ProjectEndpoint!);

        // Entra ID (az login / managed identity) is the preferred path; the API key
        // is a convenience fallback for the simplest possible demo setup.
        var azureClient = settings.ApiKey is null
            ? new AzureOpenAIClient(endpoint, new DefaultAzureCredential())
            : new AzureOpenAIClient(endpoint, new AzureKeyCredential(settings.ApiKey));

        return azureClient.GetChatClient(settings.ModelDeploymentName).AsIChatClient();
    }
}
