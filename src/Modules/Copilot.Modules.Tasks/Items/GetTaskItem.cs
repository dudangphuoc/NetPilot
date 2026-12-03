using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Items;

[RequiresPermission("tasks.read")]
public sealed record GetTaskItemQuery(Guid WorkspaceId, Guid ItemId) : IQuery<ItemRow>;

public sealed class GetTaskItemQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<GetTaskItemQuery, ItemRow>
{
    public async ValueTask<ItemRow> Handle(GetTaskItemQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return await db.GetItemAsync(q.WorkspaceId, q.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }
}
