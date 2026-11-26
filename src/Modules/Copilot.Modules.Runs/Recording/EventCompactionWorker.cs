using Copilot.Data;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Runs.Recording;

/// <summary>FIX-12: every few minutes merges the streamed deltas of runs that finished a while ago, so runs.events
/// keeps one row per message part instead of one per token. Replay and traces read merged rows the same way.</summary>
public sealed class EventCompactionWorker(IServiceScopeFactory scopes, IClock clock, ILogger<EventCompactionWorker> log) : BackgroundService
{
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan After = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { while (await RunOnceAsync(clock.UtcNow - After, 50, stoppingToken) > 0) { } }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "event compaction failed"); }
        }
    }

    /// <summary>Compacts up to <paramref name="limit"/> runs finished before <paramref name="before"/>.</summary>
    public async Task<int> RunOnceAsync(DateTimeOffset before, int limit, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        var runs = await db.UncompactedRunsAsync(before, limit, ct);
        foreach (var run in runs)
        {
            var removed = await db.CompactEventsAsync(run.Id, ct);
            await db.MarkEventsCompactedAsync(run.Id, clock.UtcNow, ct);
            if (removed > 0) log.LogDebug("run {Run}: merged {Rows} delta rows", run.Id, removed);
        }
        return runs.Count;
    }
}
