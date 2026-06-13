using System.Text.Json;
using CollabDays.AgentApi.Agents;
using CollabDays.AgentApi.Configuration;
using CollabDays.AgentApi.Contracts;
using CollabDays.AgentApi.Conversations;
using CollabDays.AgentApi.Streaming;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

EnvFile.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(FoundrySettings.Load(builder.Configuration));
// Blocking once at startup is fine here: agent creation may reach out to the
// Microsoft Learn MCP server to list its tools (with a hard 10s cap).
builder.Services.AddSingleton(sp =>
    AgentFactory.CreateAsync(sp.GetRequiredService<FoundrySettings>(), sp.GetRequiredService<ILoggerFactory>())
        .GetAwaiter().GetResult());
builder.Services.AddSingleton<IConversationStore>(_ => new InMemoryConversationStore());
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();

var settings = app.Services.GetRequiredService<FoundrySettings>();
app.Logger.LogInformation("Agent backend mode: {Mode} (model: {Model})", settings.Mode, settings.ModelDeploymentName);
_ = app.Services.GetRequiredService<AIAgent>(); // build the agent (and connect MCP) at startup, not on first request
if (settings.Mode == AgentBackendMode.Offline)
{
    app.Logger.LogWarning(
        "Running in OFFLINE demo mode with scripted replies — set FOUNDRY_PROJECT_ENDPOINT and FOUNDRY_MODEL_DEPLOYMENT_NAME to use a real Foundry model.");
}

app.MapGet("/health", (FoundrySettings foundry) =>
    Results.Ok(new HealthResponse("ok", foundry.Mode.ToString().ToLowerInvariant(), foundry.ModelDeploymentName)));

app.MapPost("/chat/new", async (AIAgent agent, IConversationStore store, CancellationToken cancellationToken) =>
{
    var conversation = store.Create(await agent.CreateSessionAsync(cancellationToken));
    return Results.Ok(new NewConversationResponse(conversation.Id));
});

app.MapPost("/chat", async (ChatRequest request, AIAgent agent, IConversationStore store, HttpContext context) =>
{
    if (string.IsNullOrWhiteSpace(request.Message))
    {
        return Results.BadRequest(new { error = "message is required" });
    }

    if (string.IsNullOrWhiteSpace(request.ConversationId))
    {
        return Results.BadRequest(new { error = "conversationId is required — call POST /chat/new first" });
    }

    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("CollabDays.Chat");
    var cancellationToken = context.RequestAborted;

    // Unknown ids are adopted as new sessions so a chat survives backend restarts mid-demo.
    var conversation = store.GetOrAdd(request.ConversationId, await agent.CreateSessionAsync(cancellationToken));

    await conversation.Gate.WaitAsync(cancellationToken);
    try
    {
        var sse = await SseWriter.StartAsync(context, cancellationToken);
        var toolCallNames = new Dictionary<string, string>();

        try
        {
            await foreach (var update in agent.RunStreamingAsync(
                request.Message, conversation.Session, cancellationToken: cancellationToken))
            {
                foreach (var content in update.Contents)
                {
                    switch (content)
                    {
                        case FunctionCallContent call:
                            toolCallNames[call.CallId] = call.Name;
                            await sse.WriteAsync(
                                ChatEventNames.ToolCall,
                                new ToolCallEvent(
                                    call.CallId,
                                    call.Name,
                                    JsonSerializer.Serialize(call.Arguments ?? new Dictionary<string, object?>())),
                                cancellationToken);
                            break;

                        case FunctionResultContent result:
                            await sse.WriteAsync(
                                ChatEventNames.ToolResult,
                                new ToolResultEvent(
                                    result.CallId,
                                    toolCallNames.GetValueOrDefault(result.CallId, "tool"),
                                    ToolOutput.Format(result.Result)),
                                cancellationToken);
                            break;

                        case TextContent text when !string.IsNullOrEmpty(text.Text):
                            await sse.WriteAsync(ChatEventNames.Token, new TokenEvent(text.Text), cancellationToken);
                            break;
                    }
                }
            }

            await sse.WriteAsync(ChatEventNames.Done, new DoneEvent(Guid.NewGuid().ToString("N")), cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The client pressed stop or navigated away — nothing left to write.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Agent run failed for conversation {ConversationId}", conversation.Id);
            try
            {
                await sse.WriteAsync(
                    ChatEventNames.Error,
                    new ErrorEvent($"The agent hit a snag: {ex.Message}"),
                    CancellationToken.None);
            }
            catch
            {
                // response already gone — nothing we can do
            }
        }

        return Results.Empty;
    }
    finally
    {
        conversation.Gate.Release();
        store.Touch(conversation.Id);
    }
});

app.Run();

/// <summary>Exposed for WebApplicationFactory-based integration tests.</summary>
public partial class Program;
