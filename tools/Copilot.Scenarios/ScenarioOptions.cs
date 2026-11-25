namespace Copilot.Scenarios;

/// <summary>[prompts-root] [--pg admin-conn] [--db db-root] [--server url --api-key cpk_…]</summary>
public sealed record ScenarioOptions(string? PromptsRoot, string? Postgres, string DbRoot, string? ServerUrl, string? ApiKey)
{
    public static ScenarioOptions Parse(string[] args)
    {
        string? Value(string flag) => Array.IndexOf(args, flag) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        var positional = args.Where((a, i) => !a.StartsWith("--", StringComparison.Ordinal) && (i == 0 || !args[i - 1].StartsWith("--", StringComparison.Ordinal)));
        return new ScenarioOptions(positional.FirstOrDefault(), Value("--pg"), Value("--db") ?? "db", Value("--server"), Value("--api-key"));
    }
}
