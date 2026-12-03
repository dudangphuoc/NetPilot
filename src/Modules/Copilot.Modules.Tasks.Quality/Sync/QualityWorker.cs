using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Quality.Sync;

public sealed class QualityWorker(QualityWorkerSteps steps, ILogger<QualityWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { while (await steps.RunNextAsync(stoppingToken)) { } }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "tasks quality poll failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
