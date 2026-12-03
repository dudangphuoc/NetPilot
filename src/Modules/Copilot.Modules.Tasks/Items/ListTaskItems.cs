using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Items;

[RequiresPermission("tasks.read")]
public sealed record ListTaskItemsQuery(Guid WorkspaceId, Guid? ProjectId, string? Status, Guid? AssigneePersonId, Guid? AfterId, int Limit,
    Guid? SprintId = null, bool Backlog = false) : IQuery<List<ItemRow>>;

public sealed class ListTaskItemsQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskItemsQuery, List<ItemRow>>
{
    public async ValueTask<List<ItemRow>> Handle(ListTaskItemsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Core, ct);
        var status = string.IsNullOrWhiteSpace(q.Status) ? null : q.Status.Trim();
        return await db.ListItemsAsync(q.WorkspaceId, q.ProjectId, status, q.AssigneePersonId, q.AfterId, Math.Clamp(q.Limit <= 0 ? 50 : q.Limit, 1, 200),
            q.Backlog ? null : q.SprintId, q.Backlog, ct);
    }
}
