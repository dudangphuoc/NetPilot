using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Runs.Queue;

/// <summary>Fails this node's leftover jobs at start, then claims every 3 s: jobs queued while this node was full or
/// written by a node that cannot run them.</summary>
public sealed class RunQueuePoller(RunQueueWorker worker, ILogger<RunQueuePoller> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await worker.FailLeftoversAsync(stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await worker.ClaimAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "run queue poll failed"); }
        }
    }
}
