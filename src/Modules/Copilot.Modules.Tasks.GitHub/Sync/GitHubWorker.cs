using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.GitHub.Sync;

public sealed class GitHubWorker(GitHubWorkerSteps steps, ILogger<GitHubWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        var ticks = 0;
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    while (await steps.ApplyNextDeliveryAsync(stoppingToken)) { }
                    while (await steps.SyncNextRepoAsync(stoppingToken)) { }
                    if (++ticks % 720 == 0) await steps.PurgeAsync(stoppingToken);
                }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "tasks github poll failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
