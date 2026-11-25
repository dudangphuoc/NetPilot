using Copilot.Data;
using Npgsql;

namespace Copilot.Cli;

/// <summary>copilot db apply|status: migrations are a deployment step, never run by the server (20/02 §3).</summary>
public static class DbCommands
{
    public static async Task<int> ApplyAsync(CliOptions o)
    {
        await using var source = NpgsqlDataSource.Create(o.Connection);
        var scripts = ScriptRunner.Discover(o.Get("db") ?? "db");
        var count = await new ScriptRunner(source, Console.Out).ApplyAsync(scripts, CancellationToken.None);
        Console.WriteLine($"{count} migration(s) applied, {scripts.Count} known");
        return 0;
    }

    public static async Task<int> StatusAsync(CliOptions o)
    {
        await using var source = NpgsqlDataSource.Create(o.Connection);
        var scripts = ScriptRunner.Discover(o.Get("db") ?? "db");
        var pending = await new ScriptRunner(source, Console.Out).PendingAsync(scripts, CancellationToken.None);
        foreach (var s in scripts) Console.WriteLine($"{(pending.Contains(s) ? "pending" : "applied")}  {s.Id}");
        return pending.Count == 0 ? 0 : 1;
    }
}
