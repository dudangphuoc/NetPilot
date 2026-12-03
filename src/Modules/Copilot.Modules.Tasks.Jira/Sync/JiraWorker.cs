using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraWorker(JiraRunner runner, ILogger<JiraWorker> log) : BackgroundService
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
                    while (await runner.ClaimAsync(stoppingToken) is { } claim) await runner.RunAsync(claim, stoppingToken);
                }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "jira sync poll failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
