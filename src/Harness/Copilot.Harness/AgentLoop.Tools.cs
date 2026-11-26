using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop
{
    private const int MaxParallelTools = 4;

    /// <summary>Calls in model order; allowed read-only server tools are deferred and run together (at most
    /// <see cref="MaxParallelTools"/>), keeping their slot so events and the tool message stay in order.</summary>
    private async IAsyncEnumerable<RunEvent> HandleCallsAsync(RunCheckpoint run, AgentDefinition agent, List<FunctionCallContent> calls, [EnumeratorCancellation] CancellationToken ct)
    {
        var deferred = new List<DeferredCall>();
        foreach (var call in calls)
        {
            var args = ToolJson.Serialize(call.Arguments);
            yield return new ToolCallStarted(run.RunId, ++run.Seq, clock.UtcNow, call.CallId, call.Name);
            yield return new ToolCallArguments(run.RunId, ++run.Seq, clock.UtcNow, call.CallId, args);
            if (run.ClientTools.Any(c => c.Name == call.Name) && agent.AllowClientTools)
            {
                run.Pending.Add(new PendingCall(call.CallId, call.Name, args, "client", null, ""));
                yield return new ClientToolRequested(run.RunId, ++run.Seq, clock.UtcNow, call.CallId, call.Name, args);
                continue;
            }
            if (agent.Dynamic && ExpertTools.IsMeta(call.Name)) { yield return await RunMetaAsync(run, call, ct); continue; }
            var (done, tool) = await DecideAndRunAsync(run, agent, call, args, ct);
            if (done is not null) { yield return done; continue; }
            deferred.Add(new DeferredCall(call, tool!, run.CompletedResults.Count));
            run.CompletedResults.Add(new FunctionResultContent(call.CallId, null));
        }
        await foreach (var e in RunDeferredAsync(run, agent, deferred, ct)) yield return e;
    }

    private sealed record DeferredCall(FunctionCallContent Call, AIFunction Tool, int Slot);

    private async IAsyncEnumerable<RunEvent> RunDeferredAsync(RunCheckpoint run, AgentDefinition agent, List<DeferredCall> deferred, [EnumeratorCancellation] CancellationToken ct)
    {
        using var gate = new SemaphoreSlim(MaxParallelTools);
        var scope = ScopeOf(run);
        var tasks = deferred.Select(async d =>
        {
            await gate.WaitAsync(ct);
            try { return await InvokeAsync(d.Tool, d.Call.Arguments, scope, agent.Limits, ct); }
            finally { gate.Release(); }
        }).ToList();
        for (var i = 0; i < deferred.Count; i++)
        {
            var (json, isError) = await tasks[i];
            run.CompletedResults[deferred[i].Slot] = new FunctionResultContent(deferred[i].Call.CallId, ToolJson.ParseValue(json));
            yield return new ToolCallCompleted(run.RunId, ++run.Seq, clock.UtcNow, deferred[i].Call.CallId, json, isError);
        }
    }

    /// <summary>Governance first; returns the finished event, or the tool of an allowed read-only call.</summary>
    private async ValueTask<(RunEvent? Done, AIFunction? Deferred)> DecideAndRunAsync(RunCheckpoint run, AgentDefinition agent, FunctionCallContent call, string args, CancellationToken ct)
    {
        var tool = (await tools.ResolveAsync(PatternsOf(agent, run), ScopeOf(run), ct)).FirstOrDefault(t => t.Name == call.Name);
        if (tool is null) return (AddResult(run, call.CallId, ToolJson.Error("TOOL_NOT_FOUND", $"Tool '{call.Name}' is not available to this agent"), true), null);
        var sideEffect = ToolMetadata.IsSideEffect(tool);
        var context = new ToolCallContext(run.RunId, run.Agent, run.UserId, call.CallId, call.Name,
            call.Arguments?.AsReadOnly() ?? new Dictionary<string, object?>().AsReadOnly(), sideEffect, run.WorkspaceId, run.Environment);
        var decision = await DecideAsync(context, ct);
        switch (decision.Kind)
        {
            case ToolDecisionKind.Deny:
                return (AddResult(run, call.CallId, ToolJson.Error("GOV_DENIED", decision.Reason), true), null);
            case ToolDecisionKind.RequireApproval:
                var approvalId = Guid.CreateVersion7().ToString();
                run.Pending.Add(new PendingCall(call.CallId, call.Name, args, "approval", approvalId, decision.Rule));
                return (new ApprovalRequested(run.RunId, ++run.Seq, clock.UtcNow, approvalId, call.CallId, call.Name, args, decision.Rule), null);
            default:
                if (!sideEffect) return (null, tool);
                var (json, isError) = await InvokeAsync(tool, call.Arguments, ScopeOf(run), agent.Limits, ct);
                return (AddResult(run, call.CallId, json, isError), null);
        }
    }

    private async ValueTask<ToolDecision> DecideAsync(ToolCallContext call, CancellationToken ct)
    {
        using var activity = HarnessTelemetry.Start("governance.decide", call.RunId);
        activity?.SetTag("gen_ai.tool.name", call.Tool);
        foreach (var middleware in _toolMiddleware)
            if (await middleware.DecideAsync(call, ct) is { Kind: not ToolDecisionKind.Allow } decision)
            {
                activity?.SetTag("copilot.decision", decision.Kind.ToString());
                return decision;
            }
        activity?.SetTag("copilot.decision", nameof(ToolDecisionKind.Allow));
        return ToolDecision.Allow;
    }

    private static async ValueTask<(string Json, bool IsError)> InvokeAsync(AIFunction tool, IDictionary<string, object?>? args, ProviderScope scope, AgentLimits limits, CancellationToken ct)
    {
        using var activity = HarnessTelemetry.Start("agent.tool_call", scope.RunId ?? "");
        activity?.SetTag("gen_ai.tool.name", tool.Name);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(limits.ToolTimeoutSeconds));
        try { return (ToolJson.Value(await tool.InvokeAsync(new AIFunctionArguments(args) { Context = new Dictionary<object, object?> { [ProviderScope.Key] = scope } }, timeout.Token)), false); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            HarnessTelemetry.Fail(activity, "TOOL_TIMEOUT");
            return (ToolJson.Error("TOOL_TIMEOUT", $"{tool.Name} exceeded {limits.ToolTimeoutSeconds}s"), true);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            HarnessTelemetry.Fail(activity, "TOOL_FAILED", e.Message);
            return (ToolJson.Error("TOOL_FAILED", e.Message), true);
        }
    }

    private RunEvent AddResult(RunCheckpoint run, string callId, string json, bool isError)
    {
        run.CompletedResults.Add(new FunctionResultContent(callId, ToolJson.ParseValue(json)));
        return new ToolCallCompleted(run.RunId, ++run.Seq, clock.UtcNow, callId, json, isError);
    }
}
