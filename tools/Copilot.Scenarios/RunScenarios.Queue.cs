using Copilot.Data;
using Copilot.Harness.Testing;
using Copilot.Modules.Runs.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static partial class RunScenarios
{
    private static async Task<string?> QueueClaimsOnce(RunsFixture f)
    {
        var now = TimeProvider.System.GetUtcNow();
        var ids = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToList();
        await using (var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
            foreach (var id in ids) await db.EnqueueRunAsync(id, "queue-test-" + id, "resume", "{}", now, CancellationToken.None);
        }
        var claims = await Task.WhenAll(Enumerable.Range(0, 3).Select(async i =>
        {
            await using var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IWriteSession>().ClaimRunsAsync("node-" + i, 4, now, CancellationToken.None);
        }));
        var mine = claims.SelectMany(c => c).Where(j => ids.Contains(j.Id)).ToList();
        await using (var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
            foreach (var j in mine) await db.FinishJobAsync(j.Id, "failed", now, CancellationToken.None);
        }
        var (turn, events) = await f.ChatAsync(f.Erin, new Copilot.Modules.Runs.Threads.StartChatCommand(f.Workspace, "ops", null, null, "qua hàng đợi", []),
            ScriptedTurn.Say("xong"));
        await f.WaitAsync(turn.RunId);
        var open = await OpenJobsAsync(f, turn.RunId);
        for (var i = 0; open > 0 && i < 100; i++) { await Task.Delay(100); open = await OpenJobsAsync(f, turn.RunId); }
        return Expect(mine.Count == ids.Count && mine.Select(j => j.Id).Distinct().Count() == ids.Count, $"claimed {mine.Count} rows, {mine.Select(j => j.Id).Distinct().Count()} distinct")
            ?? Expect(events.LastOrDefault() is Copilot.Harness.RunFinished, "queued chat turn did not finish")
            ?? Expect(open == 0, "the chat turn's job is still queued or taken");
    }

    private static async Task<int> OpenJobsAsync(RunsFixture f, string runId)
    {
        await using var read = f.Get<IServiceScopeFactory>().CreateAsyncScope();
        return await read.ServiceProvider.GetRequiredService<IReadSession>().QueuedForAsync(runId, CancellationToken.None);
    }

    private static async Task<string?> Replay(RunsFixture f)
    {
        var first = await f.RunAsync(f.Workspace, f.Gina, ScriptedTurn.Call("weather_get", "w1", Args(("city", "Huế"))), ScriptedTurn.Say("Huế 31 độ"));
        var runId = first[0].RunId;
        var replay = new ScriptedChatClient(ScriptedTurn.Say("trả lời mới"));
        f.Model.Current = replay;
        var newId = await f.As(f.Gina, m => m.Send(new Copilot.Modules.Runs.Commands.ReplayRunCommand(f.Workspace, runId, 2)).AsTask());
        await f.WaitAsync(newId);
        var store = f.Get<Copilot.Harness.IRunStore>();
        var copy = await store.LoadAsync(newId, CancellationToken.None);
        var original = await store.LoadAsync(runId, CancellationToken.None);
        var seen = replay.Requests.Count == 1 ? replay.Requests[0].Messages : [];
        var bad = await Throws<Copilot.Cqrs.InvalidArgumentException>(() => f.As(f.Gina, m => m.Send(new Copilot.Modules.Runs.Commands.ReplayRunCommand(f.Workspace, runId, 9)).AsTask()));
        return Expect(copy is { Status: Copilot.Harness.RunStatus.Completed } && copy.Messages[^1].Text == "trả lời mới", $"replay status {copy?.Status}")
            ?? Expect(seen.Any(m => m.Role == Microsoft.Extensions.AI.ChatRole.Tool) && seen[^1].Role == Microsoft.Extensions.AI.ChatRole.Tool, "replay model did not get the step-1 tool result as last message")
            ?? Expect(original!.Messages[^1].Text == "Huế 31 độ", "original run changed")
            ?? Expect(bad?.Reason == "RUN_STEP_NOT_FOUND", "replay from a missing step accepted");
    }
}
