using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Copilot.Security;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Cancel a run: stops its execution here or, through NOTIFY, on the node that runs it (FIX-13), or closes a
/// suspended / interrupted run. Status cancelled, event RunFailed RUN_CANCELLED.</summary>
[Access(AccessKind.Authenticated)]
public sealed record CancelRunCommand(string RunId) : ICommand<bool>;

/// <summary>Handles <see cref="CancelRunCommand"/>.</summary>
public sealed class CancelRunCommandHandler(IWriteSession db, IClock clock, RunAccess access, IRunStore store, RunExecutor executor)
    : ICommandHandler<CancelRunCommand, bool>
{
    public async ValueTask<bool> Handle(CancelRunCommand c, CancellationToken ct)
    {
        await access.RequireAsync(c.RunId, "gov.approve", ct);
        if (executor.Cancel(c.RunId)) await executor.WaitAsync(c.RunId);
        var run = await store.LoadAsync(c.RunId, ct) ?? throw new NotFoundException("RUN_NOT_FOUND", "No such run");
        if (run.Status is RunStatus.Running) await db.NotifyCancelAsync(c.RunId, ct);
        if (run.Status is not (RunStatus.Suspended or RunStatus.Interrupted or RunStatus.Running))
            throw new PreconditionException("RUN_ALREADY_ENDED", $"Run is {run.Status.ToString().ToLowerInvariant()}");
        run.Status = RunStatus.Cancelled;
        run.Seq = Math.Max(run.Seq, await db.MaxEventSeqAsync(run.RunId, ct));
        var failed = new RunFailed(run.RunId, ++run.Seq, clock.UtcNow, "RUN_CANCELLED", "Cancelled");
        await store.SaveAsync(run, ct);
        await db.InsertEventAsync(run.RunId, failed.Seq, failed.At, nameof(RunFailed), JsonSerializer.Serialize(failed, RunsJson.Default.RunFailed), ct);
        return true;
    }
}
