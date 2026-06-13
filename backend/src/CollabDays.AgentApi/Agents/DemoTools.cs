using System.ComponentModel;
using System.Globalization;

namespace CollabDays.AgentApi.Agents;

/// <summary>
/// Functions the agent can call. Deliberately simple and deterministic so they are easy to narrate on stage.
/// </summary>
public static class DemoTools
{
    private static readonly TimeZoneInfo Amsterdam = ResolveAmsterdamTimeZone();

    private static readonly (string Track, string Blurb)[] Sessions =
    [
        ("AI", """
            ### AI track — Room Amsterdam
            - **11:00 — "Building a modern AI chat app with Microsoft Agent Framework & Foundry"** by Renato Romão. A live build of the very app you are chatting with right now: Next.js UI, Agent Framework backend, Foundry-hosted model.
            - **13:30 — "Responsible AI in practice"** — a panel with Dutch AI community leads on shipping AI features users can trust.
            """),
        ("Microsoft 365", """
            ### Microsoft 365 track — Room Utrecht
            - **10:00 — "Copilot extensibility deep dive"** — declarative agents, plugins and Graph connectors, demo-first.
            - **15:00 — "Teams development in 2026"** — what changed, what to adopt, what to retire.
            """),
        ("Power Platform", """
            ### Power Platform track — Room Rotterdam
            - **11:00 — "From maker to pro: ALM for Power Platform"** — pipelines, environments and source control without tears.
            - **14:30 — "Copilot Studio in the enterprise"** — patterns from real deployments.
            """),
        ("Azure", """
            ### Azure track — Room Eindhoven
            - **10:00 — "Azure Container Apps in production"** — scaling, ingress and revisions in anger.
            - **14:30 — "Bicep beyond the basics"** — modules, registries and testing your infra.
            """),
    ];

    [Description("Gets the current date and time in the Netherlands (Europe/Amsterdam time zone).")]
    public static string GetCurrentDate()
    {
        var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Amsterdam);
        return now.ToString("dddd, d MMMM yyyy 'at' HH:mm", CultureInfo.InvariantCulture) + " (Europe/Amsterdam)";
    }

    [Description("Looks up the CollabDays Netherlands 2026 agenda for a given conference track.")]
    public static string GetSessionInfo(
        [Description("The conference track to look up: AI, Microsoft 365, Power Platform or Azure.")] string track)
    {
        var t = track?.Trim().ToLowerInvariant() ?? "";

        var match = t switch
        {
            _ when t.Contains("365") || t.Contains("m365") => "Microsoft 365",
            _ when t.Contains("power") => "Power Platform",
            _ when t.Contains("azure") => "Azure",
            _ when t.Contains("ai") => "AI",
            _ => null,
        };

        if (match is null)
        {
            var tracks = string.Join(", ", Sessions.Select(s => s.Track));
            return $"No track called \"{track}\" at CollabDays Netherlands 2026. Available tracks: {tracks}.";
        }

        return Sessions.First(s => s.Track == match).Blurb;
    }

    private static TimeZoneInfo ResolveAmsterdamTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc; // never let a missing tz database break the demo
        }
    }
}
