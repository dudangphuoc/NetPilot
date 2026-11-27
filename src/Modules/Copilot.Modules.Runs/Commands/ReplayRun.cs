using Copilot.Cqrs;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Replay a run from model step FromStep (S-15): a new run gets the conversation as it was before that step
/// and continues on the current model, prompt and tools; the original run and the thread stay unchanged.</summary>
[RequiresPermission("agent.write")]
public sealed record ReplayRunCommand(Guid WorkspaceId, string RunId, int FromStep) : ICommand<string>;

/// <summary>Handles <see cref="ReplayRunCommand"/>.</summary>
public sealed class ReplayRunCommandHandler(RunAccess access, IRunStore store, Queue.RunQueue queue) : ICommandHandler<ReplayRunCommand, string>
{
    public async ValueTask<string> Handle(ReplayRunCommand c, CancellationToken ct)
    {
        await access.RequireAsync(c.RunId, "agent.write", ct);
        var run = await store.LoadAsync(c.RunId, ct) ?? throw new NotFoundException("RUN_NOT_FOUND", "No such run");
        if (run.WorkspaceId != c.WorkspaceId.ToString()) throw new NotFoundException("RUN_NOT_FOUND", "No such run in this workspace");
        if (run.Agent.StartsWith("mcp:", StringComparison.Ordinal))
            throw new PreconditionException("RUN_MCP_SESSION", "An MCP session has no model steps of ours to replay (the model ran in the client app)");
        var cut = StepStart(run, c.FromStep) ?? throw new InvalidArgumentException("RUN_STEP_NOT_FOUND", $"Run has no model step {c.FromStep}");
        var replay = new RunCheckpoint
        {
            RunId = Guid.CreateVersion7().ToString(), ThreadId = "replay:" + run.RunId, Agent = run.Agent, UserId = run.UserId, WorkspaceId = run.WorkspaceId, Model = run.Model, Environment = run.Environment,
            AgentVersion = run.AgentVersion, Status = RunStatus.Interrupted, Step = c.FromStep - 1, Messages = [.. run.Messages.Take(cut)],
            ClientTools = [.. run.ClientTools], LoadedTools = [.. run.LoadedTools],
        };
        await store.SaveAsync(replay, ct);
        await queue.EnqueueAsync(new ResumeRequest(replay.RunId, [], []), ct);
        return replay.RunId;
    }

    /// <summary>Index of the assistant message that model step `step` produced: the run's own steps are its last
    /// `run.Step` assistant messages (earlier ones are thread history).</summary>
    private static int? StepStart(RunCheckpoint run, int step)
    {
        var answers = run.Messages.Select((m, i) => (m, i)).Where(x => x.m.Role == ChatRole.Assistant).Select(x => x.i).ToList();
        if (step < 1 || step > run.Step || answers.Count < run.Step) return null;
        return answers[answers.Count - run.Step + step - 1];
    }
}
