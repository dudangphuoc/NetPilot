using Copilot.Data;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Runs.Queue;

/// <summary>Claims queued jobs up to this node's free slots (Runs:MaxConcurrent, default 4) and starts them on the
/// RunExecutor; each job is marked done or failed when its execution ends.</summary>
public sealed class RunQueueWorker(IServiceScopeFactory scopes, RunExecutor executor, IClock clock, ILogger<RunQueueWorker> log, int maxConcurrent)
{
    private readonly SemaphoreSlim _claiming = new(1, 1);
    private readonly int _max = maxConcurrent > 0 ? maxConcurrent : 4;

    public static string Node { get; } = Environment.MachineName + ":" + Environment.ProcessId;

    public async Task ClaimAsync(CancellationToken ct)
    {
        await _claiming.WaitAsync(ct);
        try
        {
            var free = _max - executor.ActiveCount;
            if (free <= 0) return;
            await using var scope = scopes.CreateAsyncScope();
            var jobs = await scope.ServiceProvider.GetRequiredService<IWriteSession>().ClaimRunsAsync(Node, free, clock.UtcNow, ct);
            foreach (var job in jobs) Start(job);
        }
        finally { _claiming.Release(); }
    }

    public async Task FailLeftoversAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().FailNodeJobsAsync(Node, clock.UtcNow, ct);
    }

    private void Start(QueueRow job)
    {
        var started = job.Kind == "start" ? executor.Start(QueueJson.ReadRun(job.Payload)) : executor.Start(QueueJson.ReadResume(job.Payload));
        if (!started) log.LogWarning("queue job {Job}: run {Run} already executing here", job.Id, job.RunId);
        _ = executor.WaitAsync(job.RunId).ContinueWith(t => FinishAsync(job.Id, started && t.IsCompletedSuccessfully ? "done" : "failed"),
            CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default).Unwrap();
    }

    private async Task FinishAsync(Guid id, string state)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().FinishJobAsync(id, state, clock.UtcNow, CancellationToken.None);
        await ClaimAsync(CancellationToken.None);
    }
}
