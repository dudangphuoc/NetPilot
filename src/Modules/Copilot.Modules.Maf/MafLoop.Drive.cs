using System.Runtime.CompilerServices;
using Copilot.Harness;
using Copilot.Maf.Sdk;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf;

public sealed partial class MafLoop
{
    public const int MaxPasses = 16;

    /// <summary>Passes of the MAF agent: each pass ends when MAF hands back approval requests; governance answers them
    /// (decided ones go in as the next pass's input) until none are left or a person must decide.</summary>
    private async IAsyncEnumerable<RunEvent> DriveAsync(RunCheckpoint run, MafAgentRegistration reg, IReadOnlyList<ChatMessage> input,
        [EnumeratorCancellation] CancellationToken ct)
    {
        run.Status = RunStatus.Running;
        var (agent, gate) = await BuildAsync(run, reg, ct);
        List<ChatMessage> fresh = [.. input];
        HashSet<string> answering = [];
        HashSet<string> denied = [.. run.Pending.Where(p => p.Kind == AutoDeny).Select(p => p.CallId)];
        for (var pass = 0; pass < MaxPasses; pass++)
        {
            if (fresh.Count == 0)
            {
                (fresh, answering) = Responses(run);
                run.Messages.AddRange(fresh);
            }
            var session = await SessionForAsync(run, agent, fresh.Count, answering, ct);
            run.Step++;
            yield return new StepStarted(run.RunId, ++run.Seq, clock.UtcNow, run.Step, "agent");
            var requests = new List<ToolApprovalRequestContent>();
            (string Code, string Message)? failure = null;
            await foreach (var e in PassAsync(run, agent, session, fresh, requests, denied, f => failure = f, ct)) yield return e;
            fresh = [];
            if (failure is { } fail)
            {
                yield return await FailAsync(run, fail.Code, fail.Message, ct);
                yield break;
            }
            foreach (var request in requests)
                await foreach (var e in DecideAsync(run, gate, request, denied, ct)) yield return e;
            if (run.Pending.Any(p => p.Kind == "approval"))
            {
                yield return await SuspendAsync(run, ct);
                yield break;
            }
            if (run.Pending.Count == 0) break;
        }
        yield return await FinishAsync(run, ct);
    }

    private async ValueTask<RunEvent> FinishAsync(RunCheckpoint run, CancellationToken ct)
    {
        run.Status = RunStatus.Completed;
        var finished = new RunFinished(run.RunId, ++run.Seq, clock.UtcNow, "completed", run.InputTokens, run.OutputTokens);
        await store.SaveAsync(run, ct);
        return finished;
    }

    /// <summary>Session holding everything before the new input, plus the approval requests the input answers.</summary>
    private static ValueTask<AgentSession> SessionForAsync(RunCheckpoint run, AIAgent agent, int freshCount, HashSet<string> answering, CancellationToken ct)
    {
        var history = run.Messages.Take(run.Messages.Count - freshCount).ToList();
        var answered = history.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Where(r => answering.Contains(r.RequestId));
        return MafSessionState.BuildAsync(agent, history, answered, ct);
    }

    /// <summary>One MAF run: history comes from the session built from the checkpoint, input is only what is new; the
    /// output messages are appended to the checkpoint.</summary>
    private async IAsyncEnumerable<RunEvent> PassAsync(RunCheckpoint run, AIAgent agent, AgentSession session, List<ChatMessage> input,
        List<ToolApprovalRequestContent> requests, HashSet<string> denied, Action<(string, string)> fail, [EnumeratorCancellation] CancellationToken ct)
    {
        var messageId = Guid.CreateVersion7().ToString();
        var collected = new List<AgentResponseUpdate>();
        await using var updates = agent.RunStreamingAsync(input, session, cancellationToken: ct).GetAsyncEnumerator(ct);
        while (true)
        {
            var (ok, error) = await MoveAsync(updates);
            if (error is { } e) { fail(e); yield break; }
            if (!ok) break;
            collected.Add(updates.Current);
            foreach (var ev in Map(run, updates.Current, messageId, requests, denied)) yield return ev;
        }
        run.Messages.AddRange(collected.ToAgentResponse().Messages);
        MafSessionState.Scrub(run.Messages);
    }

    /// <summary>Copilot governance answers one MAF approval request: allow → approved on the next pass; deny → rejected
    /// with GOV_DENIED (event emitted now); require_approval → a person decides (run suspends).</summary>
    private async IAsyncEnumerable<RunEvent> DecideAsync(RunCheckpoint run, GovernanceGate gate, ToolApprovalRequestContent request, HashSet<string> denied,
        [EnumeratorCancellation] CancellationToken ct)
    {
        if (request.ToolCall is not FunctionCallContent call) yield break;
        var args = ToolJson.Serialize(call.Arguments);
        var decision = await gate.DecideAsync(call, ct);
        yield return new ToolCallStarted(run.RunId, ++run.Seq, clock.UtcNow, call.CallId, call.Name);
        yield return new ToolCallArguments(run.RunId, ++run.Seq, clock.UtcNow, call.CallId, args);
        switch (decision.Kind)
        {
            case ToolDecisionKind.Allow:
                run.Pending.Add(new PendingCall(call.CallId, call.Name, args, AutoAllow, ApprovalKey(run, request.RequestId), decision.Rule));
                break;
            case ToolDecisionKind.Deny:
                run.Pending.Add(new PendingCall(call.CallId, call.Name, args, AutoDeny, ApprovalKey(run, request.RequestId), decision.Reason));
                denied.Add(call.CallId);
                yield return new ToolCallCompleted(run.RunId, ++run.Seq, clock.UtcNow, call.CallId, ToolJson.Error("GOV_DENIED", decision.Reason), true);
                break;
            default:
                run.Pending.Add(new PendingCall(call.CallId, call.Name, args, "approval", ApprovalKey(run, request.RequestId), decision.Rule));
                yield return new ApprovalRequested(run.RunId, ++run.Seq, clock.UtcNow, ApprovalKey(run, request.RequestId), call.CallId, call.Name, args, decision.Rule);
                break;
        }
    }

    /// <summary>Copilot's approval id: MAF request ids come from the model's call ids, which are not unique across runs
    /// (scripted or deterministic models reuse them), so the run id scopes them.</summary>
    private static string ApprovalKey(RunCheckpoint run, string requestId) => run.RunId + "/" + requestId;

    private static string RequestIdOf(string approvalId) => approvalId[(approvalId.IndexOf('/') + 1)..];

    /// <summary>Decided calls as MEAI approval responses (consumed: removed from Pending). MAF invokes the call stored with
    /// the request, so arguments edited by the approver are written into that request too.</summary>
    private static (List<ChatMessage> Messages, HashSet<string> RequestIds) Responses(RunCheckpoint run)
    {
        var decided = run.Pending.Where(p => p.Kind is AutoAllow or AutoDeny).ToList();
        run.Pending.RemoveAll(p => p.Kind is AutoAllow or AutoDeny);
        if (decided.Count == 0) return ([], []);
        foreach (var request in run.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>())
            if (request.ToolCall is FunctionCallContent call && decided.FirstOrDefault(p => p.ApprovalId == ApprovalKey(run, request.RequestId) && p.Kind == AutoAllow) is { } d)
                call.Arguments = ToolJson.ParseArguments(d.ArgsJson);
        List<ChatMessage> messages = [new ChatMessage(ChatRole.User, [.. decided.Select(p => (AIContent)new ToolApprovalResponseContent(RequestIdOf(p.ApprovalId!), p.Kind == AutoAllow,
            new FunctionCallContent(p.CallId, p.Tool, ToolJson.ParseArguments(p.ArgsJson))) { Reason = p.Kind == AutoDeny ? "GOV_DENIED: " + p.Rule : null })])];
        return (messages, [.. decided.Select(p => RequestIdOf(p.ApprovalId!))]);
    }

    /// <summary>MAF updates → RunEvents; results of calls Copilot denied are skipped (their GOV_DENIED event was already
    /// emitted).</summary>
    private IEnumerable<RunEvent> Map(RunCheckpoint run, AgentResponseUpdate update, string messageId, List<ToolApprovalRequestContent> requests, HashSet<string> denied)
    {
        foreach (var content in update.Contents)
        {
            switch (content)
            {
                case TextContent { Text.Length: > 0 } t:
                    yield return new TextDelta(run.RunId, ++run.Seq, clock.UtcNow, messageId, t.Text);
                    break;
                case ToolApprovalRequestContent request:
                    requests.Add(request);
                    break;
                case FunctionResultContent result when !denied.Contains(result.CallId):
                    var json = ToolJson.Value(result.Result);
                    yield return new ToolCallCompleted(run.RunId, ++run.Seq, clock.UtcNow, result.CallId, json, result.Exception is not null);
                    break;
                case UsageContent usage:
                    run.InputTokens += usage.Details.InputTokenCount ?? 0;
                    run.OutputTokens += usage.Details.OutputTokenCount ?? 0;
                    break;
            }
        }
    }

    private static async ValueTask<(bool Ok, (string Code, string Message)? Error)> MoveAsync(IAsyncEnumerator<AgentResponseUpdate> updates)
    {
        try { return (await updates.MoveNextAsync(), null); }
        catch (ProviderException e) { return (false, (e.Code, e.Message)); }
        catch (Exception e) when (e is not OperationCanceledException) { return (false, (ProviderCodes.Unavailable, e.Message)); }
    }

    private async ValueTask<RunEvent> SuspendAsync(RunCheckpoint run, CancellationToken ct)
    {
        run.Status = RunStatus.Suspended;
        var suspended = new RunSuspended(run.RunId, ++run.Seq, clock.UtcNow, "awaiting_approval", run.Pending.Count(p => p.Kind == "approval"));
        await store.SaveAsync(run, ct);
        return suspended;
    }

    private async ValueTask<RunEvent> FailAsync(RunCheckpoint run, string code, string message, CancellationToken ct)
    {
        run.Status = RunStatus.Failed;
        var failed = new RunFailed(run.RunId, ++run.Seq, clock.UtcNow, code, message);
        await store.SaveAsync(run, ct);
        return failed;
    }
}
