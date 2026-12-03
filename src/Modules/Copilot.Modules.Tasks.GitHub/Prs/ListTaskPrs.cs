using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Prs;

[RequiresPermission("tasks.read")]
public sealed record ListTaskPrsQuery(Guid WorkspaceId, Guid ItemId) : IQuery<List<TaskPrRow>>;

public sealed class ListTaskPrsQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListTaskPrsQuery, List<TaskPrRow>>
{
    public async ValueTask<List<TaskPrRow>> Handle(ListTaskPrsQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return await db.ListItemPrsAsync(q.WorkspaceId, q.ItemId, ct);
    }
}
