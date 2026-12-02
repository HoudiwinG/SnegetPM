/// <summary>
/// Loads KEY=VALUE pairs from a local .env into process environment.
/// Existing environment variables are never overwritten (Compose / OS win).
/// </summary>
internal static class EnvFileLoader
{
    private static readonly (string Alias, string Canonical)[] Aliases =
    [
        ("JWT_SIGNING_KEY", "Jwt__Key"),
        ("ADMIN_PASSWORD", "ADMIN_PASSWORD"),
        ("DATABASE_URL", "ConnectionStrings__Default")
    ];

    public static void LoadIfPresent()
    {
        foreach (var path in CandidatePaths())
        {
            if (!File.Exists(path))
                continue;

            foreach (var line in File.ReadLines(path))
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                    continue;

                var eq = trimmed.IndexOf('=');
                if (eq <= 0)
                    continue;

                var key = trimmed[..eq].Trim();
                var value = Unquote(trimmed[(eq + 1)..].Trim());
                if (key.Length == 0)
                    continue;

                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                    Environment.SetEnvironmentVariable(key, value);

                foreach (var (alias, canonical) in Aliases)
                {
                    if (!string.Equals(key, alias, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(canonical)))
                        Environment.SetEnvironmentVariable(canonical, value);
                }
            }

            return;
        }
    }

    private static IEnumerable<string> CandidatePaths()
    {
        var cwd = Directory.GetCurrentDirectory();
        yield return Path.Combine(cwd, ".env");
        yield return Path.GetFullPath(Path.Combine(cwd, "..", ".env"));
        yield return Path.GetFullPath(Path.Combine(cwd, "..", "..", ".env"));
        yield return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".env"));
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2
            && ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')))
            return value[1..^1];
        return value;
    }
}
