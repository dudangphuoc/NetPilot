using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Layouts;

[Access(AccessKind.Authenticated)]
public sealed record ListReportLayoutsQuery(Guid? ProjectId, bool TemplatesOnly) : IQuery<List<LayoutRow>>;

public sealed class ListReportLayoutsQueryHandler(IReadSession db, LayoutScope scope) : IQueryHandler<ListReportLayoutsQuery, List<LayoutRow>>
{
    public async ValueTask<List<LayoutRow>> Handle(ListReportLayoutsQuery q, CancellationToken ct)
    {
        var owner = await scope.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        return q.TemplatesOnly ? await db.LayoutTemplatesAsync(owner.UserId, ct) : await db.LayoutListAsync(owner.ProjectId, owner.OwnerUserId, ct);
    }
}
