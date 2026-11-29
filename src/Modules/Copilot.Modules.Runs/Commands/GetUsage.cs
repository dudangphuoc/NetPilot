using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Commands;

[RequiresPermission("workspace.read")]
public sealed record GetUsageQuery(Guid WorkspaceId, int Days = 30, bool Mine = false) : IQuery<UsageView>;

public sealed class GetUsageQueryHandler(IReadSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<GetUsageQuery, UsageView>
{
    public async ValueTask<UsageView> Handle(GetUsageQuery q, CancellationToken ct)
    {
        var wide = !q.Mine && await auth.HasAsync(q.WorkspaceId, "usage.read", ct);
        var rows = await db.RunUsageAsync(q.WorkspaceId, new DateTimeOffset(clock.UtcNow.UtcDateTime.Date, TimeSpan.Zero).AddDays(-Math.Clamp(q.Days, 1, 365) + 1), wide ? null : user.RequireUser(), ct);
        return new UsageView(rows, wide);
    }
}
