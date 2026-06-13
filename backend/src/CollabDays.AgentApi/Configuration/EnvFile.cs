namespace CollabDays.AgentApi.Configuration;

/// <summary>
/// Minimal .env loader so `cp .env.example .env && dotnet run` just works —
/// .NET has no built-in dotenv support. Real environment variables always win.
/// </summary>
public static class EnvFile
{
    public static void Load()
    {
        var path = Probe();
        if (path is null)
        {
            return;
        }

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#') || !line.Contains('='))
            {
                continue;
            }

            var separator = line.IndexOf('=');
            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim().Trim('"');

            if (key.Length > 0 && value.Length > 0 &&
                Environment.GetEnvironmentVariable(key) is null)
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    /// <summary>Looks for .env in the working directory and up to two parents (repo-root runs).</summary>
    private static string? Probe()
    {
        var dir = Directory.GetCurrentDirectory();
        for (var depth = 0; depth < 3 && dir is not null; depth++)
        {
            var candidate = Path.Combine(dir, ".env");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = Path.GetDirectoryName(dir);
        }

        return null;
    }
}
