using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop
{
    /// <summary>Work node (C-51): the tool loop; when a routed question gets an answer without its tool, the check node
    /// retries once (text of the first try is held, never streamed).</summary>
    private async IAsyncEnumerable<RunEvent> ContinueAsync(RunCheckpoint run, AgentDefinition agent, [EnumeratorCancellation] CancellationToken ct)
    {
        run.Status = RunStatus.Running;
        var work = System.Diagnostics.Stopwatch.GetTimestamp();
        var firstStep = run.Step;
        if (agent.Dynamic) yield return new NodeEntered(run.RunId, ++run.Seq, clock.UtcNow, RunNodes.Work, run.LoadedTools.Count == 0 ? "chat" : string.Join(", ", run.LoadedTools));
        while (run.Step < agent.Limits.MaxSteps)
        {
            var turns = new List<ModelTurn>();
            await foreach (var e in ModelStepAsync(run, agent, turns, ct)) yield return e;
            var turn = turns[^1];
            if (turn.Error is not null)
            {
                if (agent.Dynamic) yield return WorkDone(run, work, firstStep, "failed");
                yield return await FailAsync(run, turn.ErrorCode ?? ProviderCodes.Unavailable, turn.Error, ct);
                yield break;
            }
            if (turn.Calls.Count == 0)
            {
                if (agent.Dynamic) yield return WorkDone(run, work, firstStep, "answered");
                yield return await FinishAsync(run, "completed", ct);
                yield break;
            }
            yield return new StepStarted(run.RunId, ++run.Seq, clock.UtcNow, run.Step, "tools");
            await foreach (var e in HandleCallsAsync(run, agent, turn.Calls, ct)) yield return e;
            if (run.Pending.Count > 0)
            {
                if (agent.Dynamic) yield return WorkDone(run, work, firstStep, "waiting");
                yield return await SuspendAsync(run, ct);
                yield break;
            }
            FlushResults(run);
            await store.SaveAsync(run, ct);
        }
        if (agent.Dynamic) yield return WorkDone(run, work, firstStep, "max_steps");
        yield return await FinishAsync(run, "max_steps", ct);
    }

    /// <summary>One model step; when the question requires a tool the first try is held and, without a call, handed to the
    /// check node. The last turn in <paramref name="turns"/> is the one that counts.</summary>
    private async IAsyncEnumerable<RunEvent> ModelStepAsync(RunCheckpoint run, AgentDefinition agent, List<ModelTurn> turns,
        [EnumeratorCancellation] CancellationToken ct)
    {
        run.Step++;
        yield return new StepStarted(run.RunId, ++run.Seq, clock.UtcNow, run.Step, "model");
        var mustCall = agent.Dynamic && run.RoutedPlugins.Count > 0 && !run.ToolChecked && !UsedTool(run);
        var before = run.Messages.Count;
        var turn = new ModelTurn { Hold = mustCall };
        turns.Add(turn);
        await foreach (var e in CallModelAsync(run, agent, turn, mustCall, ct)) yield return e;
        if (turn.Error is null && mustCall && turn.Calls.Count == 0)
        {
            var retry = new ModelTurn();
            turns.Add(retry);
            await foreach (var e in CheckAsync(run, agent, before, retry, ct)) yield return e;
        }
        else if (turn.Calls.Count == 0)
            foreach (var held in turn.Held) yield return held with { Seq = ++run.Seq, At = clock.UtcNow };
    }

    /// <summary>Check node (C-51): drop the answer that skipped a required tool and ask once more, naming the tools and
    /// requiring a call; <paramref name="retry"/> receives the second response.</summary>
    private async IAsyncEnumerable<RunEvent> CheckAsync(RunCheckpoint run, AgentDefinition agent, int before, ModelTurn retry,
        [EnumeratorCancellation] CancellationToken ct)
    {
        run.ToolChecked = true;
        var check = System.Diagnostics.Stopwatch.GetTimestamp();
        var names = string.Join(", ", (await tools.ResolveAsync(run.LoadedTools, ScopeOf(run), ct)).Select(t => t.Name));
        yield return new NodeEntered(run.RunId, ++run.Seq, clock.UtcNow, RunNodes.Check, names);
        run.Messages.RemoveRange(before, run.Messages.Count - before);
        var nudge = new ChatMessage(ChatRole.User, $"[Copilot] This request needs a tool. Call one of: {names} now, with arguments taken from my question. Do not answer from memory.");
        run.Messages.Add(nudge);
        run.Step++;
        yield return new StepStarted(run.RunId, ++run.Seq, clock.UtcNow, run.Step, "model");
        await foreach (var e in CallModelAsync(run, agent, retry, true, ct)) yield return e;
        run.Messages.Remove(nudge);
        yield return new NodeExited(run.RunId, ++run.Seq, clock.UtcNow, RunNodes.Check, retry.Calls.Count > 0 ? "retried: tool called" : "retried: still no tool",
            (long)System.Diagnostics.Stopwatch.GetElapsedTime(check).TotalMilliseconds);
    }

    private NodeExited WorkDone(RunCheckpoint run, long started, int firstStep, string how) =>
        new(run.RunId, ++run.Seq, clock.UtcNow, RunNodes.Work, $"{how} · {run.Step - firstStep} step(s)",
            (long)System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);

    /// <summary>A real tool (not tool_search / tool_load) was already called in this run.</summary>
    private static bool UsedTool(RunCheckpoint run) =>
        run.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().Any(c => !ExpertTools.IsMeta(c.Name));

    private async IAsyncEnumerable<RunEvent> CallModelAsync(RunCheckpoint run, AgentDefinition agent, ModelTurn turn, bool requireTool,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var scope = ScopeOf(run) with { Tier = agent.Tier };
        var options = scope.ApplyTo(new ChatOptions { Tools = [.. ToolsFor(agent, run, await tools.ResolveAsync(PatternsOf(agent, run), scope, ct))] });
        if (agent.Dynamic) options.Temperature ??= 0.2f;
        if (requireTool) options.ToolMode = ChatToolMode.RequireAny;
        var messageId = Guid.CreateVersion7().ToString();
        var size = ContextSize.Of(run.Messages, options.Tools);
        using var activity = HarnessTelemetry.Start("agent.model_call", run.RunId, System.Diagnostics.ActivityKind.Client);
        activity?.SetTag("copilot.step", run.Step);
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        await using var updates = chat.GetStreamingResponseAsync(run.Messages, options, ct).GetAsyncEnumerator(ct);
        while (true)
        {
            var (ok, code, error) = await TryMoveNextAsync(updates);
            (turn.ErrorCode, turn.Error) = (code, error);
            if (!ok) break;
            turn.Updates.Add(updates.Current);
            if (Reasoning(updates.Current) is { Length: > 0 } thought) yield return new ReasoningDelta(run.RunId, ++run.Seq, clock.UtcNow, messageId, thought);
            if (updates.Current.Text is { Length: > 0 } text)
            {
                var delta = new TextDelta(run.RunId, ++run.Seq, clock.UtcNow, messageId, text);
                if (turn.Hold) turn.Held.Add(delta); else yield return delta;
            }
        }
        if (turn.Error is not null)
        {
            HarnessTelemetry.Fail(activity, turn.ErrorCode ?? ProviderCodes.Unavailable, turn.Error);
            yield break;
        }
        var response = Complete(run, turn);
        Tag(activity, response);
        yield return new StepFinished(run.RunId, ++run.Seq, clock.UtcNow, run.Step, "model", response.Usage?.InputTokenCount ?? 0,
            response.Usage?.OutputTokenCount ?? 0, (long)System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds, response.ModelId ?? "")
        {
            SystemChars = size.System, SummaryChars = size.Summary, ToolChars = size.Tools, MessageChars = size.Messages, CostMicros = CostOf(response),
        };
    }

    private static void Tag(System.Diagnostics.Activity? activity, ChatResponse response)
    {
        activity?.SetTag("gen_ai.response.model", response.ModelId);
        activity?.SetTag("gen_ai.usage.input_tokens", response.Usage?.InputTokenCount ?? 0);
        activity?.SetTag("gen_ai.usage.output_tokens", response.Usage?.OutputTokenCount ?? 0);
        activity?.SetTag("copilot.cost_micros", CostOf(response));
    }

    private static long CostOf(ChatResponse response) =>
        response.Usage?.AdditionalCounts?.TryGetValue(UsageCounts.CostMicros, out var cost) == true ? cost : 0;

    private static string Reasoning(ChatResponseUpdate update) => string.Concat(update.Contents.OfType<TextReasoningContent>().Select(r => r.Text));

    private static ChatResponse Complete(RunCheckpoint run, ModelTurn turn)
    {
        var response = turn.Updates.ToChatResponse();
        run.Messages.AddRange(response.Messages);
        run.InputTokens += response.Usage?.InputTokenCount ?? 0;
        run.OutputTokens += response.Usage?.OutputTokenCount ?? 0;
        run.CostMicros += CostOf(response);
        turn.Calls.AddRange(response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>());
        return response;
    }

    private static IEnumerable<AITool> ToolsFor(AgentDefinition agent, RunCheckpoint run, IReadOnlyList<AIFunction> resolved)
    {
        foreach (var tool in resolved) yield return tool;
        if (agent.Dynamic) foreach (var meta in ExpertTools.Declarations()) yield return meta;
        if (!agent.AllowClientTools) yield break;
        foreach (var c in run.ClientTools)
            yield return AIFunctionFactory.CreateDeclaration(c.Name, c.Description, ToolJson.ParseObject(c.JsonSchema));
    }

    private static async ValueTask<(bool Ok, string? Code, string? Error)> TryMoveNextAsync(IAsyncEnumerator<ChatResponseUpdate> updates)
    {
        try { return (await updates.MoveNextAsync(), null, null); }
        catch (ProviderException e) { return (false, e.Code, e.Message); }
        catch (Exception e) when (e is not OperationCanceledException) { return (false, null, e.Message); }
    }

    private static Guid? WorkspaceOf(RunCheckpoint run) => Guid.TryParse(run.WorkspaceId, out var ws) ? ws : null;

    private static ProviderScope ScopeOf(RunCheckpoint run) =>
        new(Guid.TryParse(run.WorkspaceId, out var ws) ? ws : null, Guid.TryParse(run.UserId, out var user) ? user : null, run.RunId,
            ThreadId: Guid.TryParse(run.ThreadId, out var thread) ? thread : null, Model: run.Model);

    private async ValueTask<RunEvent> SuspendAsync(RunCheckpoint run, CancellationToken ct)
    {
        run.Status = RunStatus.Suspended;
        var reason = run.Pending.Any(p => p.Kind == "approval") ? "awaiting_approval" : "awaiting_client";
        var suspended = new RunSuspended(run.RunId, ++run.Seq, clock.UtcNow, reason, run.Pending.Count);
        await store.SaveAsync(run, ct);
        return suspended;
    }

    private static void FlushResults(RunCheckpoint run)
    {
        if (run.CompletedResults.Count == 0) return;
        run.Messages.Add(new ChatMessage(ChatRole.Tool, [.. run.CompletedResults]));
        run.CompletedResults.Clear();
    }
}
