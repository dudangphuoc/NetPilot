using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.GitHub.Prs;

[RequiresPermission("tasks.read")]
public sealed record ListTaskPrsQuery(Guid WorkspaceId, Guid ItemId) : IQuery<List<TaskPrRow>>;

public sealed class ListTaskPrsQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskPrsQuery, List<TaskPrRow>>
{
    public async ValueTask<List<TaskPrRow>> Handle(ListTaskPrsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.GitHub, ct);
        return await db.ListItemPrsAsync(q.WorkspaceId, q.ItemId, ct);
    }
}
