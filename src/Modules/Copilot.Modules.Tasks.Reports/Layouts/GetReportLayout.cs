using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Layouts;

[Access(AccessKind.Authenticated)]
public sealed record GetReportLayoutQuery(Guid? ProjectId, string LayoutKey) : IQuery<LayoutRow>;

public sealed class GetReportLayoutQueryHandler(IReadSession db, LayoutScope scope) : IQueryHandler<GetReportLayoutQuery, LayoutRow>
{
    public static NotFoundException NotFound() => new("TASKS_REPORT_LAYOUT_NOT_FOUND", "No such report layout");

    public async ValueTask<LayoutRow> Handle(GetReportLayoutQuery q, CancellationToken ct)
    {
        var owner = await scope.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        return await db.LayoutLatestAsync(q.LayoutKey, owner.ProjectId, owner.OwnerUserId, ct) ?? throw NotFound();
    }
}
