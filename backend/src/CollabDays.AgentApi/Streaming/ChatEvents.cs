using System.Text.Json;

namespace CollabDays.AgentApi.Streaming;

/// <summary>SSE event names — the contract shared with the frontend.</summary>
public static class ChatEventNames
{
    public const string Token = "token";
    public const string ToolCall = "tool_call";
    public const string ToolResult = "tool_result";
    public const string Done = "done";
    public const string Error = "error";
}

public sealed record TokenEvent(string Text);

public sealed record ToolCallEvent(string CallId, string Name, string Arguments);

public sealed record ToolResultEvent(string CallId, string Name, string Result);

public sealed record DoneEvent(string MessageId);

public sealed record ErrorEvent(string Message);

public static class ToolOutput
{
    /// <summary>Renders a tool result as display text, unwrapping JSON strings.</summary>
    public static string Format(object? result) => result switch
    {
        null => "",
        string s => s,
        JsonElement { ValueKind: JsonValueKind.String } el => el.GetString() ?? "",
        JsonElement el => el.GetRawText(),
        _ => JsonSerializer.Serialize(result),
    };
}
