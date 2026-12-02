using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorWorker(ConnectorRunner runner, ConnectorPurger purger, ConnectorOptions options, ILogger<ConnectorWorker> log) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(0, Math.Max(1, options.Workers)).Select(_ => LoopAsync(stoppingToken)));

    private async Task LoopAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    while (await runner.ClaimAsync(stoppingToken) is { } claim)
                        await runner.RunAsync(claim.WorkspaceId, claim.ConnectorId, claim.Lease, claim.RunId, stoppingToken);
                    while (await purger.PurgeOnceAsync(stoppingToken) > 0) { }
                }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "knowledge connector poll failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
