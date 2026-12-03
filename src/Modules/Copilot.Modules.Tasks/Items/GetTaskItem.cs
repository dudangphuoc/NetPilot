using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Items;

[RequiresPermission("tasks.read")]
public sealed record GetTaskItemQuery(Guid WorkspaceId, Guid ItemId) : IQuery<ItemRow>;

public sealed class GetTaskItemQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<GetTaskItemQuery, ItemRow>
{
    public async ValueTask<ItemRow> Handle(GetTaskItemQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Core, ct);
        return await db.GetItemAsync(q.WorkspaceId, q.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }
}
