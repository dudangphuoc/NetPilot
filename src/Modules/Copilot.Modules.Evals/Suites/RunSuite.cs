using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;
using Copilot.Modules.Evals.Running;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Evals.Suites;

/// <summary>Run the workspace suite against the live model in the background; one run at a time.</summary>
[RequiresPermission("agent.write")]
public sealed record RunSuiteCommand(Guid WorkspaceId) : ICommand<Guid>;

/// <summary>Handles <see cref="RunSuiteCommand"/>.</summary>
public sealed class RunSuiteCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, IAfterCommit afterCommit, EvalRunner runner)
    : ICommandHandler<RunSuiteCommand, Guid>
{
    public async ValueTask<Guid> Handle(RunSuiteCommand c, CancellationToken ct)
    {
        if (await db.RunningCountAsync(c.WorkspaceId, clock.UtcNow.AddHours(-1), ct) > 0)
            throw new ConflictException("EVAL_RUN_IN_PROGRESS", "A suite run is already in progress");
        var cases = await db.ListCasesAsync(c.WorkspaceId, ct);
        if (cases.Count == 0) throw new InvalidArgumentException("EVAL_SUITE_EMPTY", "Add cases first (or load the starter suite)");
        var id = Ids.New();
        var userId = user.RequireUser();
        await db.InsertRunAsync(id, c.WorkspaceId, userId, cases.Count, clock.UtcNow, ct);
        afterCommit.Enqueue("eval:" + id, _ =>
        {
            runner.Start(id, c.WorkspaceId, userId, cases);
            return Task.CompletedTask;
        });
        return id;
    }
}
