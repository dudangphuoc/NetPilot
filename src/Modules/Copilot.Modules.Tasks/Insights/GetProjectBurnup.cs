using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Insights;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectBurnupQuery(Guid ProjectId, DateOnly? From, DateOnly? To) : IQuery<List<InsightBurnupRow>>;

public sealed class GetProjectBurnupQueryHandler(ProjectAccess access, ProjectInsights insights) : IQueryHandler<GetProjectBurnupQuery, List<InsightBurnupRow>>
{
    public async ValueTask<List<InsightBurnupRow>> Handle(GetProjectBurnupQuery q, CancellationToken ct) =>
        await insights.BurnupAsync(await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct), q.From, q.To, ct);
}
