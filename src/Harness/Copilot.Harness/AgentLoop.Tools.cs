using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop
{
    private async IAsyncEnumerable<RunEvent> HandleCallsAsync(RunCheckpoint run, AgentDefinition agent, List<FunctionCallContent> calls, [EnumeratorCancellation] CancellationToken ct)
    {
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
            yield return agent.Dynamic && ExpertTools.IsMeta(call.Name) ? await RunMetaAsync(run, call, ct) : await DecideAndRunAsync(run, agent, call, args, ct);
        }
    }

    private async ValueTask<RunEvent> DecideAndRunAsync(RunCheckpoint run, AgentDefinition agent, FunctionCallContent call, string args, CancellationToken ct)
    {
        var tool = (await tools.ResolveAsync(PatternsOf(agent, run), ScopeOf(run), ct)).FirstOrDefault(t => t.Name == call.Name);
        if (tool is null) return AddResult(run, call.CallId, ToolJson.Error("TOOL_NOT_FOUND", $"Tool '{call.Name}' is not available to this agent"), true);
        var context = new ToolCallContext(run.RunId, run.Agent, run.UserId, call.CallId, call.Name,
            call.Arguments?.AsReadOnly() ?? new Dictionary<string, object?>().AsReadOnly(), ToolMetadata.IsSideEffect(tool), run.WorkspaceId, run.Environment);
        var decision = await DecideAsync(context, ct);
        switch (decision.Kind)
        {
            case ToolDecisionKind.Deny:
                return AddResult(run, call.CallId, ToolJson.Error("GOV_DENIED", decision.Reason), true);
            case ToolDecisionKind.RequireApproval:
                var approvalId = Guid.CreateVersion7().ToString();
                run.Pending.Add(new PendingCall(call.CallId, call.Name, args, "approval", approvalId, decision.Rule));
                return new ApprovalRequested(run.RunId, ++run.Seq, clock.UtcNow, approvalId, call.CallId, call.Name, args, decision.Rule);
            default:
                var (json, isError) = await InvokeAsync(tool, call.Arguments, ScopeOf(run), agent.Limits, ct);
                return AddResult(run, call.CallId, json, isError);
        }
    }

    private async ValueTask<ToolDecision> DecideAsync(ToolCallContext call, CancellationToken ct)
    {
        foreach (var middleware in _toolMiddleware)
            if (await middleware.DecideAsync(call, ct) is { Kind: not ToolDecisionKind.Allow } decision) return decision;
        return ToolDecision.Allow;
    }

    private static async ValueTask<(string Json, bool IsError)> InvokeAsync(AIFunction tool, IDictionary<string, object?>? args, ProviderScope scope, AgentLimits limits, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(limits.ToolTimeoutSeconds));
        try { return (ToolJson.Value(await tool.InvokeAsync(new AIFunctionArguments(args) { Context = new Dictionary<object, object?> { [ProviderScope.Key] = scope } }, timeout.Token)), false); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return (ToolJson.Error("TOOL_TIMEOUT", $"{tool.Name} exceeded {limits.ToolTimeoutSeconds}s"), true); }
        catch (Exception e) when (e is not OperationCanceledException) { return (ToolJson.Error("TOOL_FAILED", e.Message), true); }
    }

    private RunEvent AddResult(RunCheckpoint run, string callId, string json, bool isError)
    {
        run.CompletedResults.Add(new FunctionResultContent(callId, ToolJson.ParseValue(json)));
        return new ToolCallCompleted(run.RunId, ++run.Seq, clock.UtcNow, callId, json, isError);
    }
}
