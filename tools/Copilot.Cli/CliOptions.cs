namespace Copilot.Cli;

/// <summary>"copilot &lt;group&gt; &lt;verb&gt; --key value…"; the connection comes from --conn or
/// COPILOT_DB.</summary>
public sealed record CliOptions(string Command, IReadOnlyDictionary<string, string> Values)
{
    public string Connection => Get("conn") ?? Environment.GetEnvironmentVariable("COPILOT_DB")
        ?? throw new InvalidOperationException("Pass --conn or set COPILOT_DB");

    public string? Get(string key) => Values.TryGetValue(key, out var v) ? v : null;

    public string Require(string key) => Get(key) ?? throw new InvalidOperationException($"Missing --{key}");

    public static CliOptions Parse(string[] args)
    {
        var words = args.TakeWhile(a => !a.StartsWith("--", StringComparison.Ordinal)).Take(2);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].StartsWith("--", StringComparison.Ordinal)) values[args[i][2..]] = args[i + 1];
        return new CliOptions(string.Join(' ', words), values);
    }

    public static int Usage()
    {
        Console.Error.WriteLine("""
            copilot db apply   [--db db] [--conn …]          apply migrations in db/<schema>/
            copilot db status  [--db db] [--conn …]          list applied and pending migrations
            copilot admin bootstrap --email e --name n --workspace slug [--workspace-name n] [--pepper p] [--conn …]
                                                   (COPILOT_ADMIN_PASSWORD sets the admin password)
            """);
        return 2;
    }
}
