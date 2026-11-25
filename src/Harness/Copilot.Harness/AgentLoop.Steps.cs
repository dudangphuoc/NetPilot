using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop
{
    private async IAsyncEnumerable<RunEvent> ContinueAsync(RunCheckpoint run, AgentDefinition agent, [EnumeratorCancellation] CancellationToken ct)
    {
        run.Status = RunStatus.Running;
        while (run.Step < agent.Limits.MaxSteps)
        {
            run.Step++;
            yield return new StepStarted(run.RunId, ++run.Seq, clock.UtcNow, run.Step, "model");
            var turn = new ModelTurn();
            await foreach (var e in CallModelAsync(run, agent, turn, ct)) yield return e;
            if (turn.Error is not null)
            {
                yield return await FailAsync(run, "PROVIDER_UNAVAILABLE", turn.Error, ct);
                yield break;
            }
            if (turn.Calls.Count == 0)
            {
                yield return await FinishAsync(run, "completed", ct);
                yield break;
            }
            yield return new StepStarted(run.RunId, ++run.Seq, clock.UtcNow, run.Step, "tools");
            await foreach (var e in HandleCallsAsync(run, agent, turn.Calls, ct)) yield return e;
            if (run.Pending.Count > 0)
            {
                yield return await SuspendAsync(run, ct);
                yield break;
            }
            FlushResults(run);
            await store.SaveAsync(run, ct);
        }
        yield return await FinishAsync(run, "max_steps", ct);
    }

    private async IAsyncEnumerable<RunEvent> CallModelAsync(RunCheckpoint run, AgentDefinition agent, ModelTurn turn, [EnumeratorCancellation] CancellationToken ct)
    {
        var options = new ChatOptions { Tools = [.. ToolsFor(agent, run)] };
        var messageId = Guid.CreateVersion7().ToString();
        await using var updates = chat.GetStreamingResponseAsync(run.Messages, options, ct).GetAsyncEnumerator(ct);
        while (true)
        {
            var (ok, error) = await TryMoveNextAsync(updates);
            turn.Error = error;
            if (!ok) break;
            turn.Updates.Add(updates.Current);
            if (updates.Current.Text is { Length: > 0 } text) yield return new TextDelta(run.RunId, ++run.Seq, clock.UtcNow, messageId, text);
        }
        if (turn.Error is null) Complete(run, turn);
    }

    private static void Complete(RunCheckpoint run, ModelTurn turn)
    {
        var response = turn.Updates.ToChatResponse();
        run.Messages.AddRange(response.Messages);
        run.InputTokens += response.Usage?.InputTokenCount ?? 0;
        run.OutputTokens += response.Usage?.OutputTokenCount ?? 0;
        turn.Calls.AddRange(response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>());
    }

    private IEnumerable<AITool> ToolsFor(AgentDefinition agent, RunCheckpoint run)
    {
        foreach (var tool in tools.Resolve(agent.Tools)) yield return tool;
        if (!agent.AllowClientTools) yield break;
        foreach (var c in run.ClientTools)
            yield return AIFunctionFactory.CreateDeclaration(c.Name, c.Description, ToolJson.ParseObject(c.JsonSchema));
    }

    private static async ValueTask<(bool Ok, string? Error)> TryMoveNextAsync(IAsyncEnumerator<ChatResponseUpdate> updates)
    {
        try { return (await updates.MoveNextAsync(), null); }
        catch (Exception e) when (e is not OperationCanceledException) { return (false, e.Message); }
    }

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
