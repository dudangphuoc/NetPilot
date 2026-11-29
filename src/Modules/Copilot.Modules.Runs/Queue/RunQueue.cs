using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Queue;

public sealed class RunQueue(IWriteSession db, IClock clock, IAfterCommit afterCommit, RunQueueWorker worker)
{
    public Task EnqueueAsync(RunRequest request, CancellationToken ct) =>
        AddAsync(request.RunId ?? throw new ArgumentException("RunId is required"), "start", QueueJson.Write(request), ct);

    public Task EnqueueAsync(ResumeRequest request, CancellationToken ct) => AddAsync(request.RunId, "resume", QueueJson.Write(request), ct);

    private async Task AddAsync(string runId, string kind, string payload, CancellationToken ct)
    {
        var id = Ids.New();
        await db.EnqueueRunAsync(id, runId, kind, payload, clock.UtcNow, ct);
        afterCommit.Enqueue("queue:" + id, worker.ClaimAsync);
    }
}
