using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Insights;

[Access(AccessKind.Authenticated)]
public sealed record GetIterationProgressQuery(Guid ProjectId, Guid? IterationId) : IQuery<List<InsightIterationRow>>;

public sealed class GetIterationProgressQueryHandler(ProjectAccess access, ProjectInsights insights)
    : IQueryHandler<GetIterationProgressQuery, List<InsightIterationRow>>
{
    public async ValueTask<List<InsightIterationRow>> Handle(GetIterationProgressQuery q, CancellationToken ct) =>
        await insights.IterationsAsync(await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct), q.IterationId, ct);
}
