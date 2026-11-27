using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Runs, tokens and cost per day, agent and user over the last Days days (C-42): the whole workspace with
/// usage.read (or Mine = only the caller), otherwise the caller's own usage.</summary>
[RequiresPermission("workspace.read")]
public sealed record GetUsageQuery(Guid WorkspaceId, int Days = 30, bool Mine = false) : IQuery<UsageView>;

/// <summary>Handles <see cref="GetUsageQuery"/>.</summary>
public sealed class GetUsageQueryHandler(IReadSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<GetUsageQuery, UsageView>
{
    public async ValueTask<UsageView> Handle(GetUsageQuery q, CancellationToken ct)
    {
        var wide = !q.Mine && await auth.HasAsync(q.WorkspaceId, "usage.read", ct);
        var rows = await db.RunUsageAsync(q.WorkspaceId, new DateTimeOffset(clock.UtcNow.UtcDateTime.Date, TimeSpan.Zero).AddDays(-Math.Clamp(q.Days, 1, 365) + 1), wide ? null : user.RequireUser(), ct);
        return new UsageView(rows, wide);
    }
}
