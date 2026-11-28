using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;
using Copilot.Modules.Evals.Running;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Evals.Suites;

/// <summary>Run the workspace suite against the live model in the background; one run at a time. Suite empty = every
/// case; Model empty = the workspace default; each case runs Repeats times (1–5, C-50).</summary>
[RequiresPermission("agent.write")]
public sealed record RunSuiteCommand(Guid WorkspaceId, string Model = "", string Suite = "", int Repeats = 1) : ICommand<Guid>;

/// <summary>Handles <see cref="RunSuiteCommand"/>.</summary>
public sealed class RunSuiteCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, IAfterCommit afterCommit, EvalRunner runner)
    : ICommandHandler<RunSuiteCommand, Guid>
{
    public async ValueTask<Guid> Handle(RunSuiteCommand c, CancellationToken ct)
    {
        if (c.Repeats is < 1 or > 5 || c.Model.Trim().Length > 120)
            throw new ValidationException(new Dictionary<string, string> { ["run"] = "repeats 1–5, model at most 120 characters" });
        if (await db.RunningCountAsync(c.WorkspaceId, clock.UtcNow.AddHours(-1), ct) > 0)
            throw new ConflictException("EVAL_RUN_IN_PROGRESS", "A suite run is already in progress");
        var cases = (await db.ListCasesAsync(c.WorkspaceId, ct)).Where(x => c.Suite.Length == 0 || x.Suite == c.Suite).ToList();
        if (cases.Count == 0) throw new InvalidArgumentException("EVAL_SUITE_EMPTY", "Add cases first (or load the starter suite)");
        var id = Ids.New();
        var userId = user.RequireUser();
        var model = c.Model.Trim();
        await db.InsertRunAsync(id, c.WorkspaceId, userId, cases.Count * c.Repeats, clock.UtcNow, model, c.Suite, c.Repeats, ct);
        afterCommit.Enqueue("eval:" + id, _ =>
        {
            runner.Start(id, c.WorkspaceId, userId, cases, model, c.Repeats);
            return Task.CompletedTask;
        });
        return id;
    }
}
