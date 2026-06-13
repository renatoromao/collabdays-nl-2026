using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;

namespace CollabDays.AgentApi.Streaming;

/// <summary>Minimal Server-Sent Events writer (named events with JSON data payloads).</summary>
public sealed class SseWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpResponse _response;

    private SseWriter(HttpResponse response) => _response = response;

    public static async Task<SseWriter> StartAsync(HttpContext context, CancellationToken cancellationToken)
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.Headers.ContentType = "text/event-stream; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache, no-store";
        context.Response.Headers["X-Accel-Buffering"] = "no"; // disable proxy buffering
        context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
        await context.Response.Body.FlushAsync(cancellationToken);
        return new SseWriter(context.Response);
    }

    public async Task WriteAsync<T>(string eventName, T payload, CancellationToken cancellationToken)
    {
        var data = JsonSerializer.Serialize(payload, JsonOptions);
        await _response.WriteAsync($"event: {eventName}\ndata: {data}\n\n", cancellationToken);
        await _response.Body.FlushAsync(cancellationToken);
    }
}
