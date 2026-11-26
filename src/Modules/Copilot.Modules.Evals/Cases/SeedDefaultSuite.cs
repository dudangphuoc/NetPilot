using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Evals.Cases;

/// <summary>Add the 10 starter cases for the dynamic expert to a workspace (skips names that already exist).</summary>
[RequiresPermission("agent.write")]
public sealed record SeedDefaultSuiteCommand(Guid WorkspaceId) : ICommand<int>;

/// <summary>Handles <see cref="SeedDefaultSuiteCommand"/>.</summary>
public sealed class SeedDefaultSuiteCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<SeedDefaultSuiteCommand, int>
{
    public async ValueTask<int> Handle(SeedDefaultSuiteCommand c, CancellationToken ct)
    {
        var existing = (await db.ListCasesAsync(c.WorkspaceId, ct)).Select(x => x.Name).ToHashSet();
        var added = 0;
        foreach (var (name, input, criteria) in DefaultSuite.Cases.Where(x => !existing.Contains(x.Name)))
        {
            await db.UpsertCaseAsync(Ids.New(), c.WorkspaceId, name, "auto", input, EvalsJson.Write(criteria), null, clock.UtcNow, ct);
            added++;
        }
        return added;
    }
}
