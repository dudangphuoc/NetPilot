using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Runs.Recording;

namespace Copilot.Scenarios;

public static partial class ChatScenarios
{
    private static async Task<string?> EventsMerged(RunsFixture f)
    {
        var (turn, live) = await f.ChatAsync(f.Erin, Turn(f, "Đếm giúp tôi"), ScriptedTurn.Say("Một, ", "hai, ", "ba, ", "bốn."));
        var before = live.OfType<TextDelta>().Count();
        var worker = f.Get<EventCompactionWorker>();
        await worker.RunOnceAsync(f.Get<Copilot.Security.IClock>().UtcNow.AddMinutes(1), 500, CancellationToken.None);
        var replay = await f.FollowAsync(turn.RunId, 0);
        var deltas = replay.OfType<TextDelta>().ToList();
        var again = await worker.RunOnceAsync(f.Get<Copilot.Security.IClock>().UtcNow.AddMinutes(1), 500, CancellationToken.None);
        return Expect(before == 4, $"streamed {before} deltas")
            ?? Expect(deltas.Count == 1 && deltas[0].Delta == "Một, hai, ba, bốn.", $"after merge {deltas.Count}: '{string.Concat(deltas.Select(d => d.Delta))}'")
            ?? Expect(replay.OfType<RunFinished>().Any() && replay.Select(e => e.Seq).SequenceEqual(replay.Select(e => e.Seq).Order()), "replay order")
            ?? Expect(again == 0, $"second pass picked {again} runs");
    }
}
