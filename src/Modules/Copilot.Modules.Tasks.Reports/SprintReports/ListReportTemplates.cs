using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

[Access(AccessKind.Authenticated)]
public sealed record ListReportTemplatesQuery : IQuery<List<ReportTemplateRow>>;

public sealed class ListReportTemplatesQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListReportTemplatesQuery, List<ReportTemplateRow>>
{
    public async ValueTask<List<ReportTemplateRow>> Handle(ListReportTemplatesQuery q, CancellationToken ct) =>
        await db.ReportTemplateListAsync(user.RequireUser(), ct);
}
