using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

[RequiresPermission("tasks.read")]
public sealed record ListItemFieldDataQuery(Guid WorkspaceId, Guid[] ItemIds) : IQuery<ItemFieldData>;

public sealed class ListItemFieldDataQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListItemFieldDataQuery, ItemFieldData>
{
    public async ValueTask<ItemFieldData> Handle(ListItemFieldDataQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        if (q.ItemIds.Length == 0) return new([], []);
        return new(await db.FieldValuesForItemsAsync(q.WorkspaceId, q.ItemIds, ct), await db.FieldSubIssuesAsync(q.WorkspaceId, q.ItemIds, ct));
    }
}
