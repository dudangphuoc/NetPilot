using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Runs.Recording;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Continue an interrupted run from its last checkpoint in the background.</summary>
[Access(AccessKind.Authenticated)]
public sealed record ResumeRunCommand(string RunId) : ICommand<bool>;

/// <summary>Handles <see cref="ResumeRunCommand"/>.</summary>
public sealed class ResumeRunCommandHandler(RunAccess access, IRunStore store, IAfterCommit afterCommit, RunExecutor executor) : ICommandHandler<ResumeRunCommand, bool>
{
    public async ValueTask<bool> Handle(ResumeRunCommand c, CancellationToken ct)
    {
        await access.RequireAsync(c.RunId, "gov.approve", ct);
        if (await store.LoadAsync(c.RunId, ct) is not { Status: RunStatus.Interrupted })
            throw new PreconditionException("RUN_NOT_INTERRUPTED", "Only an interrupted run can be resumed this way");
        afterCommit.Enqueue("resume:" + c.RunId, _ =>
        {
            executor.Start(new ResumeRequest(c.RunId, [], []));
            return Task.CompletedTask;
        });
        return true;
    }
}
