using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Runs and tokens per day, agent and user over the last Days days (Admin Dashboard S-16).</summary>
[RequiresPermission("run.read")]
public sealed record GetUsageQuery(Guid WorkspaceId, int Days = 30) : IQuery<List<UsageRow>>;

/// <summary>Handles <see cref="GetUsageQuery"/>.</summary>
public sealed class GetUsageQueryHandler(IReadSession db, IClock clock) : IQueryHandler<GetUsageQuery, List<UsageRow>>
{
    public async ValueTask<List<UsageRow>> Handle(GetUsageQuery q, CancellationToken ct) =>
        await db.RunUsageAsync(q.WorkspaceId, clock.UtcNow.Date.AddDays(-Math.Clamp(q.Days, 1, 365) + 1), ct);
}
