using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Context;

public sealed class ContextEmbedWorker(ContextEmbedder embedder, ContextWorkerOptions options, ILogger<ContextEmbedWorker> log) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll([.. Enumerable.Range(0, Math.Max(1, options.Workers)).Select(_ => EmbedLoopAsync(stoppingToken)), StaleLoopAsync(stoppingToken)]);

    private async Task EmbedLoopAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    while (await embedder.EmbedNextAsync(stoppingToken)) { }
                }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "context embed poll failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task StaleLoopAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        try
        {
            do
            {
                try
                {
                    var marked = await embedder.MarkStaleAsync(stoppingToken);
                    if (marked > 0) log.LogInformation("marked {Count} context items stale", marked);
                }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "context stale pass failed"); }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
