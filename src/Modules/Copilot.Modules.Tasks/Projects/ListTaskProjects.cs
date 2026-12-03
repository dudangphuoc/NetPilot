using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Projects;

[RequiresPermission("tasks.read")]
public sealed record ListTaskProjectsQuery(Guid WorkspaceId) : IQuery<List<ProjectRow>>;

public sealed class ListTaskProjectsQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskProjectsQuery, List<ProjectRow>>
{
    public async ValueTask<List<ProjectRow>> Handle(ListTaskProjectsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Core, ct);
        return await db.ListProjectsAsync(q.WorkspaceId, ct);
    }
}
