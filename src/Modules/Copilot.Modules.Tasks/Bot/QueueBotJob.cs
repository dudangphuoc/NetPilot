using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Bot;

[Access(AccessKind.Internal)]
public sealed record QueueBotJobCommand(BotJobClaimRow Job, Guid Lease) : ICommand<Guid?>;

public sealed class QueueBotJobCommandHandler(IWriteSession db, IClock clock, BotRuns runs) : ICommandHandler<QueueBotJobCommand, Guid?>
{
    public async ValueTask<Guid?> Handle(QueueBotJobCommand c, CancellationToken ct)
    {
        var job = c.Job;
        var now = clock.UtcNow;
        var next = BotSchedule.Next(job.Cron, job.Timezone, now);
        await db.BotJobReleaseAsync(job.WorkspaceId, job.Id, c.Lease, next, ct);
        if (!await db.BotWorkspaceLiveAsync(job.WorkspaceId, ct)) return null;
        return await runs.CreateAsync(job.WorkspaceId, job.ProjectId, job.Id, job.Kind, BotRuns.Schedule, null, ct);
    }
}
