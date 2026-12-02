using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Ingestion;

public sealed class StoreMoveWorker(StoreMover mover, ILogger<StoreMoveWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    while (await mover.RunOnceAsync(stoppingToken)) { }
                }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "knowledge store move poll failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
