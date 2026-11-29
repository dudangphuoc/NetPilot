using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Runs.Recording;

namespace Copilot.Modules.Runs.Commands;

[Access(AccessKind.Authenticated)]
public sealed record ResumeRunCommand(string RunId) : ICommand<bool>;

public sealed class ResumeRunCommandHandler(RunAccess access, IRunStore store, Queue.RunQueue queue) : ICommandHandler<ResumeRunCommand, bool>
{
    public async ValueTask<bool> Handle(ResumeRunCommand c, CancellationToken ct)
    {
        await access.RequireAsync(c.RunId, "gov.approve", ct);
        if (await store.LoadAsync(c.RunId, ct) is not { Status: RunStatus.Interrupted })
            throw new PreconditionException("RUN_NOT_INTERRUPTED", "Only an interrupted run can be resumed this way");
        await queue.EnqueueAsync(new ResumeRequest(c.RunId, [], []), ct);
        return true;
    }
}
