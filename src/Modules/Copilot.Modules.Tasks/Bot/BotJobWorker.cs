using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Bot;

public sealed class BotJobWorker(BotJobSteps steps, ILogger<BotJobWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { while (await steps.RunNextAsync(stoppingToken)) { } }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "tasks bot poll failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
