using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Sprints;

[RequiresPermission("tasks.read")]
public sealed record ListTaskSprintsQuery(Guid WorkspaceId, Guid? ProjectId, bool IncludeClosed) : IQuery<List<SprintRow>>;

public sealed class ListTaskSprintsQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskSprintsQuery, List<SprintRow>>
{
    public async ValueTask<List<SprintRow>> Handle(ListTaskSprintsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Core, ct);
        return await db.ListSprintsAsync(q.WorkspaceId, q.ProjectId, q.IncludeClosed, ct);
    }
}
