namespace Copilot.Scenarios;

public sealed record ScenarioOptions(string? PromptsRoot, string? Postgres, string DbRoot, string? ServerUrl, string? ApiKey, string? KnowledgeDir = null, string[]? Only = null)
{
    public static ScenarioOptions Parse(string[] args)
    {
        string? Value(string flag) => Array.IndexOf(args, flag) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        var positional = args.Where((a, i) => !a.StartsWith("--", StringComparison.Ordinal) && (i == 0 || !args[i - 1].StartsWith("--", StringComparison.Ordinal)));
        return new ScenarioOptions(positional.FirstOrDefault(), Value("--pg"), Value("--db") ?? "db", Value("--server"), Value("--api-key"), Value("--knowledge-dir"),
            Value("--only")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
