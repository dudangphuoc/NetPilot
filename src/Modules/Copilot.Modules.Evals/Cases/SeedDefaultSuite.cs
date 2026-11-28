using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Evals.Cases;

/// <summary>Add a starter suite to a workspace: "default" (10 cases for the dynamic expert) or "tools" (tool-calling
/// measurement, C-50); skips names that already exist.</summary>
[RequiresPermission("agent.write")]
public sealed record SeedDefaultSuiteCommand(Guid WorkspaceId, string Suite = "default") : ICommand<int>;

/// <summary>Handles <see cref="SeedDefaultSuiteCommand"/>.</summary>
public sealed class SeedDefaultSuiteCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<SeedDefaultSuiteCommand, int>
{
    public async ValueTask<int> Handle(SeedDefaultSuiteCommand c, CancellationToken ct)
    {
        var existing = (await db.ListCasesAsync(c.WorkspaceId, ct)).Select(x => x.Name).ToHashSet();
        var added = 0;
        var cases = c.Suite switch
        {
            "default" => DefaultSuite.Cases.Select(x => (x.Name, x.Input, x.Criteria, History: Array.Empty<string>())),
            ToolSuite.Name => ToolSuite.Cases,
            _ => throw new InvalidArgumentException("EVAL_SUITE_UNKNOWN", "suite: default | tools"),
        };
        foreach (var (name, input, criteria, history) in cases.Where(x => !existing.Contains(x.Name)))
        {
            await db.UpsertCaseAsync(Ids.New(), c.WorkspaceId, name, "auto", input, EvalsJson.Write(criteria), null, clock.UtcNow, c.Suite, EvalsJson.Write(history), ct);
            added++;
        }
        return added;
    }
}
