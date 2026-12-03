using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public sealed class TimelineKnowledgeWorker(TimelineKnowledgeSteps steps, ILogger<TimelineKnowledgeWorker> log) : BackgroundService
{
    private const int MaxRoundsPerTick = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    for (var round = 0; round < MaxRoundsPerTick && await steps.RunNextAsync(stoppingToken); round++) { }
                }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "tasks history knowledge push poll failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
