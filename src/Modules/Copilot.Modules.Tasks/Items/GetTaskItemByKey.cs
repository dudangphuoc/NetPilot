using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Items;

[RequiresPermission("tasks.read")]
public sealed record GetTaskItemByKeyQuery(Guid WorkspaceId, string Key) : IQuery<ItemRow>;

public sealed class GetTaskItemByKeyQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<GetTaskItemByKeyQuery, ItemRow>
{
    public async ValueTask<ItemRow> Handle(GetTaskItemByKeyQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return await db.GetItemByKeyAsync(q.WorkspaceId, q.Key.Trim(), ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }
}
