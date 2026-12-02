using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Ingestion;

public sealed class KnowledgeWorker(IServiceScopeFactory scopes, SourceProcessor processor, IClock clock, ILogger<KnowledgeWorker> log,
    KnowledgeWorkerOptions options) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(0, Math.Max(1, options.Workers)).Select(_ => LoopAsync(stoppingToken)));

    private async Task LoopAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                while (await ClaimAsync(stoppingToken) is { } source) await ProcessAsync(source, stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "knowledge worker poll failed"); }
        }
    }

    private async Task<ClaimedSource?> ClaimAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        await db.AcquireClaimLockAsync(ct);
        var claimed = await db.ClaimSourceAsync(clock.UtcNow, Math.Max(1, options.WorkspaceConcurrency), ct);
        await db.CommitAsync(ct);
        return claimed;
    }

    private async Task ProcessAsync(ClaimedSource source, CancellationToken ct)
    {
        string status = "ready", error = "";
        try { await processor.RunAsync(source, ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            (status, error) = ("failed", e.Message.Length > 500 ? e.Message[..500] : e.Message);
            log.LogWarning(e, "knowledge source {Source} failed", source.Id);
        }
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().FinishSourceAsync(source.Id, status, error, clock.UtcNow, CancellationToken.None);
    }
}
