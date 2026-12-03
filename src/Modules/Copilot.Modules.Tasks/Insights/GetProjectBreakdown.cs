using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Insights;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectBreakdownQuery(Guid ProjectId, string? GroupBy) : IQuery<List<InsightBreakdownRow>>;

public sealed class GetProjectBreakdownQueryHandler(ProjectAccess access, ProjectInsights insights)
    : IQueryHandler<GetProjectBreakdownQuery, List<InsightBreakdownRow>>
{
    public async ValueTask<List<InsightBreakdownRow>> Handle(GetProjectBreakdownQuery q, CancellationToken ct) =>
        await insights.BreakdownAsync(await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct), q.GroupBy, ct);
}
