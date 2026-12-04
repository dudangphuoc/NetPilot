using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Reports.Layouts;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Snapshots;

[Access(AccessKind.Authenticated)]
public sealed record ListReportSnapshotsQuery(Guid? ProjectId) : IQuery<List<SnapshotRow>>;

public sealed class ListReportSnapshotsQueryHandler(IReadSession db, LayoutScope scope) : IQueryHandler<ListReportSnapshotsQuery, List<SnapshotRow>>
{
    public async ValueTask<List<SnapshotRow>> Handle(ListReportSnapshotsQuery q, CancellationToken ct)
    {
        var owner = await scope.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        return await db.SnapshotListAsync(owner.ProjectId, owner.OwnerUserId, ct);
    }
}
