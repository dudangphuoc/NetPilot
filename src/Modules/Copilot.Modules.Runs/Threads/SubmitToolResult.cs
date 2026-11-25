using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Recording;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Result of a client-side tool (20/01 §2): the run's user sends it, the run resumes in the background; the
/// client follows with ChatService.Resume.</summary>
[Access(AccessKind.Authenticated)]
public sealed record SubmitToolResultCommand(string RunId, string CallId, string ResultJson, bool IsError) : ICommand<bool>;

/// <summary>Handles <see cref="SubmitToolResultCommand"/>.</summary>
public sealed class SubmitToolResultCommandHandler(RunAccess access, IRunStore store, IAfterCommit afterCommit, RunExecutor executor)
    : ICommandHandler<SubmitToolResultCommand, bool>
{
    public async ValueTask<bool> Handle(SubmitToolResultCommand c, CancellationToken ct)
    {
        await access.RequireAsync(c.RunId, "gov.approve", ct);
        var run = await store.LoadAsync(c.RunId, ct);
        if (run is not { Status: RunStatus.Suspended } || run.Pending.All(p => p.CallId != c.CallId || p.Kind != "client"))
            throw new PreconditionException("RUN_NOT_AWAITING_CLIENT", "The run is not waiting for this client tool call");
        afterCommit.Enqueue("client:" + c.RunId + ":" + c.CallId, _ =>
        {
            executor.Start(new ResumeRequest(c.RunId, [], [new ClientToolResult(c.CallId, c.ResultJson, c.IsError)]));
            return Task.CompletedTask;
        });
        return true;
    }
}
