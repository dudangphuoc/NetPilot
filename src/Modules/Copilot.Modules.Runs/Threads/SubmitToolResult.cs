using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Recording;

namespace Copilot.Modules.Runs.Threads;

[Access(AccessKind.Authenticated)]
public sealed record SubmitToolResultCommand(string RunId, string CallId, string ResultJson, bool IsError) : ICommand<bool>;

public sealed class SubmitToolResultCommandHandler(RunAccess access, IRunStore store, Queue.RunQueue queue)
    : ICommandHandler<SubmitToolResultCommand, bool>
{
    public async ValueTask<bool> Handle(SubmitToolResultCommand c, CancellationToken ct)
    {
        await access.RequireAsync(c.RunId, "gov.approve", ct);
        var run = await store.LoadAsync(c.RunId, ct);
        if (run is not { Status: RunStatus.Suspended } || run.Pending.All(p => p.CallId != c.CallId || p.Kind != "client"))
            throw new PreconditionException("RUN_NOT_AWAITING_CLIENT", "The run is not waiting for this client tool call");
        await queue.EnqueueAsync(new ResumeRequest(c.RunId, [], [new ClientToolResult(c.CallId, c.ResultJson, c.IsError)]), ct);
        return true;
    }
}
