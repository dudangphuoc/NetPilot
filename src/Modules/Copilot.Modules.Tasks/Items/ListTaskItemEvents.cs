using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Items;

[RequiresPermission("tasks.read")]
public sealed record ListTaskItemEventsQuery(Guid WorkspaceId, Guid ItemId, int Limit) : IQuery<List<ItemEventRow>>;

public sealed class ListTaskItemEventsQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskItemEventsQuery, List<ItemEventRow>>
{
    public async ValueTask<List<ItemEventRow>> Handle(ListTaskItemEventsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Core, ct);
        _ = await db.GetItemAsync(q.WorkspaceId, q.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        return await db.ListItemEventsAsync(q.WorkspaceId, q.ItemId, Math.Clamp(q.Limit <= 0 ? 100 : q.Limit, 1, 500), ct);
    }
}
