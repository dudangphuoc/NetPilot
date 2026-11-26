using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop
{
    public async IAsyncEnumerable<RunEvent> ResumeAsync(ResumeRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var run = await store.LoadAsync(request.RunId, cancellationToken);
        if (run is not { Status: RunStatus.Suspended or RunStatus.Interrupted })
        {
            yield return new RunFailed(request.RunId, 0, clock.UtcNow, "RUN_NOT_SUSPENDED", $"Run '{request.RunId}' is not waiting");
            yield break;
        }
        var agentKey = run.Agent.Split('@')[0];
        var env = await EnvironmentOf(run, cancellationToken);
        var agent = await agents.GetAsync(run.AgentVersion > 0 ? $"{agentKey}@{run.AgentVersion}" : run.Agent, WorkspaceOf(run), cancellationToken);
        if (agent is not null) agent = env.Apply(agent);
        if (agent is null)
        {
            yield return await FailAsync(run, "AGENT_NOT_FOUND", $"No agent '{run.Agent}'", cancellationToken);
            yield break;
        }
        if (await CheckGatesAsync(run, cancellationToken) is { Continue: false } gate)
        {
            yield return await FailAsync(run, gate.Code, gate.Message, cancellationToken);
            yield break;
        }
        foreach (var d in request.Approvals)
            await foreach (var e in ApplyApprovalAsync(run, agent, d, cancellationToken)) yield return e;
        foreach (var r in request.ClientResults)
            if (ApplyClientResult(run, r) is { } e) yield return e;
        if (run.Pending.Count > 0)
        {
            yield return await SuspendAsync(run, cancellationToken);
            yield break;
        }
        FlushResults(run);
        await foreach (var e in ContinueAsync(run, agent, cancellationToken)) yield return e;
    }

    private async IAsyncEnumerable<RunEvent> ApplyApprovalAsync(RunCheckpoint run, AgentDefinition agent, ApprovalDecision d, [EnumeratorCancellation] CancellationToken ct)
    {
        var pending = run.Pending.FirstOrDefault(p => p.ApprovalId == d.ApprovalId);
        if (pending is null) yield break;
        run.Pending.Remove(pending);
        yield return new ApprovalResolved(run.RunId, ++run.Seq, clock.UtcNow, d.ApprovalId, d.Approved, d.DecidedBy);
        if (!d.Approved)
        {
            yield return AddResult(run, pending.CallId, ToolJson.Error("GOV_REJECTED", $"Rejected by {d.DecidedBy}"), true);
            yield break;
        }
        var tool = (await tools.ResolveAsync(PatternsOf(agent, run), ScopeOf(run), ct)).FirstOrDefault(t => t.Name == pending.Tool);
        var (json, isError) = tool is null
            ? (ToolJson.Error("TOOL_NOT_FOUND", pending.Tool), true)
            : await InvokeAsync(tool, ToolJson.ParseArguments(d.ArgsJsonOverride ?? pending.ArgsJson), ScopeOf(run), agent.Limits, ct);
        yield return AddResult(run, pending.CallId, json, isError);
    }

    private RunEvent? ApplyClientResult(RunCheckpoint run, ClientToolResult r)
    {
        var pending = run.Pending.FirstOrDefault(p => p.Kind == "client" && p.CallId == r.CallId);
        if (pending is null) return null;
        run.Pending.Remove(pending);
        return AddResult(run, r.CallId, r.ResultJson, r.IsError);
    }
}
