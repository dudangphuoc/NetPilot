using System.Runtime.CompilerServices;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Runs.Live;

/// <summary>Events after a seq: subscribe, replay the stored log, then live events; for a run another node executes,
/// NOTIFY nudges (FIX-13) trigger the catch-up and Poll is only the fallback. Null items are idle ticks.</summary>
public sealed class RunFollower(IServiceScopeFactory scopes, RunEventHub hub, Copilot.Security.IClock clock)
{
    public static readonly TimeSpan Poll = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan Idle = TimeSpan.FromSeconds(20);

    public async IAsyncEnumerable<RunEvent?> FollowAsync(string runId, long afterSeq, [EnumeratorCancellation] CancellationToken ct)
    {
        var live = hub.Subscribe(runId, out var unsubscribe);
        try
        {
            await foreach (var e in LoopAsync(runId, afterSeq, live, ct)) yield return e;
        }
        finally
        {
            unsubscribe();
        }
    }

    private async IAsyncEnumerable<RunEvent?> LoopAsync(string runId, long last, System.Threading.Channels.ChannelReader<RunEvent> live, [EnumeratorCancellation] CancellationToken ct)
    {
        var catchUp = true;
        var quietSince = clock.UtcNow;
        while (!ct.IsCancellationRequested)
        {
            if (catchUp)
            {
                catchUp = false;
                var (stored, status) = await ReadAsync(runId, last, ct);
                foreach (var e in stored)
                {
                    (last, quietSince) = (e.Seq, clock.UtcNow);
                    yield return e;
                    if (RunEventCodec.EndsStream(e) && !hub.IsProducing(runId)) yield break;
                }
                if (stored.Count == 0 && !hub.IsProducing(runId) && status is not RunStatus.Running) yield break;
            }
            var producing = hub.IsProducing(runId);
            var next = await NextLiveAsync(live, producing ? Idle : Poll, ct);
            if (next is null || next.Seq > last + 1)
            {
                catchUp = !producing || next is not null;
                if (next is null && clock.UtcNow - quietSince >= Idle) { quietSince = clock.UtcNow; yield return null; }
                continue;
            }
            if (next.Seq <= last) continue;
            (last, quietSince) = (next.Seq, clock.UtcNow);
            yield return next;
            if (RunEventCodec.EndsStream(next)) yield break;
        }
    }

    private static async Task<RunEvent?> NextLiveAsync(System.Threading.Channels.ChannelReader<RunEvent> live, TimeSpan wait, CancellationToken ct)
    {
        if (live.TryRead(out var ready)) return ready;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(wait);
        try
        {
            if (await live.WaitToReadAsync(timeout.Token)) return live.TryRead(out var e) ? e : null;
            await Task.Delay(wait, ct);
            return null;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return null; }
    }

    private async Task<(List<RunEvent> Events, RunStatus? Status)> ReadAsync(string runId, long after, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var rows = await db.ListEventsAsync(runId, after, ct);
        var run = await db.GetRunAsync(runId, ct);
        return ([.. rows.Select(r => RunEventCodec.Decode(r.Type, r.Payload)).OfType<RunEvent>()], run?.Status);
    }
}
