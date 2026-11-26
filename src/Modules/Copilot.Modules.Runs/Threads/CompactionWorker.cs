using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Writes queued compactions one at a time (SKIP LOCKED, nodes share them): the branch up to the point,
/// minus what an earlier compaction covers, summarised with the requester's model (C-32).</summary>
public sealed class CompactionWorker(IServiceScopeFactory scopes, ThreadSummarizer summarizer, IClock clock, ILogger<CompactionWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                while (await RunOnceAsync(stoppingToken)) { }
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "compaction worker poll failed"); }
        }
    }

    /// <summary>Claims and writes one queued compaction; false when none was waiting.</summary>
    public async Task<bool> RunOnceAsync(CancellationToken ct)
    {
        ClaimedCompaction? job;
        await using (var scope = scopes.CreateAsyncScope())
            job = await scope.ServiceProvider.GetRequiredService<IWriteSession>().ClaimCompactionAsync(clock.UtcNow, ct);
        if (job is null) return false;
        await ProcessAsync(job, ct);
        return true;
    }

    private async Task ProcessAsync(ClaimedCompaction job, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        try
        {
            var branch = ThreadTree.Branch(await db.ListMessagesAsync(job.ThreadId, ct), job.UptoMessageId);
            var (used, _, skipped) = ThreadTree.HistoryOf(branch, await db.ListCompactionsAsync(job.ThreadId, ct));
            var fresh = branch.Skip(skipped).ToList();
            var providerScope = new ProviderScope(job.WorkspaceId, job.RequestedBy, ThreadId: job.ThreadId);
            var (summary, input, output, model) = await summarizer.SummarizeAsync(used?.Summary, fresh, job.Instructions, providerScope, ct);
            await db.FinishCompactionAsync(job.Id, "done", summary, fresh.Count, input, output, model, "", clock.UtcNow, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "compaction {Compaction} failed", job.Id);
            var error = e.Message.Length > 500 ? e.Message[..500] : e.Message;
            await db.FinishCompactionAsync(job.Id, "failed", "", 0, 0, 0, "", error, clock.UtcNow, CancellationToken.None);
        }
    }
}
