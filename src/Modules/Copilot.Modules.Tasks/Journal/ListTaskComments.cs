using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Journal;

[RequiresPermission("tasks.read")]
public sealed record ListTaskCommentsQuery(Guid WorkspaceId, Guid ItemId, int Limit) : IQuery<List<CommentRow>>;

public sealed class ListTaskCommentsQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskCommentsQuery, List<CommentRow>>
{
    public async ValueTask<List<CommentRow>> Handle(ListTaskCommentsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Core, ct);
        _ = await db.GetItemAsync(q.WorkspaceId, q.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        return await db.ListCommentsAsync(q.WorkspaceId, q.ItemId, Math.Clamp(q.Limit <= 0 ? 200 : q.Limit, 1, 1000), ct);
    }
}
