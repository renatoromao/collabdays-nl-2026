using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace CollabDays.AgentApi.Agents;

/// <summary>
/// A scripted <see cref="IChatClient"/> used when no Foundry endpoint is configured.
/// It streams canned markdown word-by-word and emits real function calls for tool-related
/// questions, so the entire stack — SSE, tool-call cards, markdown rendering — can be
/// demoed and tested without any Azure connection. Also handy when conference WiFi dies.
/// </summary>
public sealed class OfflineDemoChatClient(int tokenDelayMilliseconds = 15) : IChatClient
{
    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        => await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var history = messages.ToList();
        var lastUserText = history.LastOrDefault(m => m.Role == ChatRole.User)?.Text ?? "";
        var responseId = Guid.NewGuid().ToString("N");

        // If the previous message is a tool result, we're in the second leg of the
        // function-invocation loop: produce the final answer instead of another call.
        var toolPhase = history.Count > 0 && history[^1].Role == ChatRole.Tool;

        if (!toolPhase && TryPlanToolCall(lastUserText, out var call))
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, [call!]) { ResponseId = responseId };
            yield break;
        }

        var reply = toolPhase ? ComposeToolFollowUp(history) : ComposeScriptedReply(lastUserText);

        foreach (var chunk in Tokenize(reply))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (tokenDelayMilliseconds > 0)
            {
                await Task.Delay(tokenDelayMilliseconds, cancellationToken);
            }

            yield return new ChatResponseUpdate(ChatRole.Assistant, chunk) { ResponseId = responseId };
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
        => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
    }

    private static bool TryPlanToolCall(string userText, out FunctionCallContent? call)
    {
        var t = userText.ToLowerInvariant();
        var callId = Guid.NewGuid().ToString("N")[..8];

        if (t.Contains("date") || t.Contains("today") || t.Contains("time") || t.Contains("clock"))
        {
            call = new FunctionCallContent(callId, "get_current_date", new Dictionary<string, object?>());
            return true;
        }

        if (t.Contains("session") || t.Contains("track") || t.Contains("agenda") ||
            t.Contains("talk") || t.Contains("schedule") || t.Contains("speaker"))
        {
            var track = t switch
            {
                _ when t.Contains("365") => "Microsoft 365",
                _ when t.Contains("power") => "Power Platform",
                _ when t.Contains("azure") => "Azure",
                _ => "AI",
            };
            call = new FunctionCallContent(callId, "get_session_info", new Dictionary<string, object?> { ["track"] = track });
            return true;
        }

        // Demo the Microsoft Learn MCP tool even in offline mode — the docs search is a
        // real network call through the MCP client, only the model is scripted.
        if (t.Contains("docs") || t.Contains("documentation") || t.Contains("learn"))
        {
            call = new FunctionCallContent(callId, "microsoft_docs_search",
                new Dictionary<string, object?> { ["query"] = userText });
            return true;
        }

        call = null;
        return false;
    }

    private static string ComposeToolFollowUp(List<ChatMessage> history)
    {
        var result = history.Where(m => m.Role == ChatRole.Tool)
            .SelectMany(m => m.Contents)
            .OfType<FunctionResultContent>()
            .LastOrDefault();

        var callName = result is null
            ? null
            : history.SelectMany(m => m.Contents)
                .OfType<FunctionCallContent>()
                .FirstOrDefault(c => c.CallId == result.CallId)?.Name;

        var resultText = result?.Result?.ToString() ?? "";

        return callName switch
        {
            "get_current_date" => $"""
                My `get_current_date` tool says it's **{resultText}**.

                That tool call you just watched — invoked by the agent, executed in .NET, rendered live in the UI — is the simplest possible demo of Agent Framework function calling. 🛠️

                *(offline demo mode — scripted reply)*
                """,
            "get_session_info" => $"""
                Straight from my `get_session_info` tool:

                {resultText}

                Want me to check another track? I know about **AI**, **Microsoft 365**, **Power Platform** and **Azure**.

                *(offline demo mode — scripted reply)*
                """,
            "microsoft_docs_search" => $"""
                That call went out to the **Microsoft Learn MCP server** — a real MCP tool
                invocation, even in offline mode. Expand the tool card above for the full
                results; here's the raw start of what came back:

                ```json
                {Truncate(resultText, 700)}
                ```

                With a real Foundry model connected, the agent reads these results and
                answers in prose with learn.microsoft.com links.

                *(offline demo mode — scripted reply; docs results are live)*
                """,
            _ => $"""
                The tool returned:

                {Truncate(resultText, 700)}

                *(offline demo mode — scripted reply)*
                """,
        };
    }

    private static string Truncate(string text, int maxLength)
        => text.Length <= maxLength ? text : text[..maxLength] + " …";

    private static string ComposeScriptedReply(string userText)
    {
        var t = userText.ToLowerInvariant();

        if (t.Contains("code") || t.Contains("example") || t.Contains("snippet"))
        {
            return """
                Here's the heart of this very demo — an agent built with the **Microsoft Agent Framework** in C#:

                ```csharp
                var chatClient = new AzureOpenAIClient(endpoint, new DefaultAzureCredential())
                    .GetChatClient(deploymentName)
                    .AsIChatClient();

                AIAgent agent = new ChatClientAgent(
                    chatClient,
                    instructions: "You are the CollabDays NL 2026 demo assistant.",
                    tools: [AIFunctionFactory.Create(DemoTools.GetCurrentDate, "get_current_date")]);

                await foreach (var update in agent.RunStreamingAsync(message, session))
                {
                    Console.Write(update.Text);
                }
                ```

                Three layers, one stream: **Next.js UI → Agent Framework → Foundry.**

                *(offline demo mode — scripted reply)*
                """;
        }

        if (t.Contains("what can you do") || t.Contains("help") || t.Contains("who are you") || t.Contains("capab"))
        {
            return """
                I'm the **CollabDays Netherlands 2026** demo agent. Here's my party trick list:

                - **Stream** every reply token-by-token over Server-Sent Events
                - **Call tools** — `get_current_date` and `get_session_info` — and show you the call live
                - **Render markdown**, including code blocks with syntax highlighting
                - **Remember** this conversation in a server-side Agent Framework thread

                Ask me *"what's on the AI track?"* or *"what's the date today?"* to see a tool call.

                *(offline demo mode — scripted reply)*
                """;
        }

        return """
            Hi! 👋 I'm the **CollabDays Netherlands 2026** demo agent.

            Every word you're reading streamed through three layers:

            1. a **Next.js** chat UI,
            2. a **Microsoft Agent Framework** agent running in ASP.NET Core,
            3. and normally a model deployed in **Microsoft Foundry** — though right now I'm in *offline demo mode*, so my replies are scripted.

            Try one of these:

            - *"What's on the AI track?"* — watch me call the `get_session_info` tool
            - *"What's the date today?"* — the `get_current_date` tool
            - *"Show me a code example"* — markdown with syntax highlighting

            *(offline demo mode — scripted reply)*
            """;
    }

    /// <summary>Split a reply into word-sized chunks so streaming looks like real token output.</summary>
    private static IEnumerable<string> Tokenize(string text)
    {
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == ' ' || text[i] == '\n')
            {
                yield return text[start..(i + 1)];
                start = i + 1;
            }
        }

        if (start < text.Length)
        {
            yield return text[start..];
        }
    }
}
