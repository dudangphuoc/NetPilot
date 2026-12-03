using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Attachments;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Comments;

[Access(AccessKind.Authenticated)]
public sealed record ListTaskCommentsV2Query(Guid WorkspaceId, Guid ItemId, int Limit) : IQuery<List<TaskCommentView>>;

public sealed class ListTaskCommentsV2QueryHandler(IReadSession db, ICurrentUser user, ProjectAccess access)
    : IQueryHandler<ListTaskCommentsV2Query, List<TaskCommentView>>
{
    public async ValueTask<List<TaskCommentView>> Handle(ListTaskCommentsV2Query q, CancellationToken ct)
    {
        await TaskDetailRoles.RequireAsync(db, access, q.WorkspaceId, ProjectRole.Read, ct);
        _ = await db.GetItemAsync(q.WorkspaceId, q.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var role = user.IsSystem ? ProjectRole.Owner : ProjectRoles.Parse((await db.ProjectGetByWorkspaceAsync(q.WorkspaceId, user.UserId, ct))?.Role);
        var person = await CommentRules.PersonAsync(db, user, q.WorkspaceId, ct);
        var rows = await db.CommentListV2Async(q.WorkspaceId, q.ItemId, Math.Clamp(q.Limit <= 0 ? 200 : q.Limit, 1, 1000), ct);
        return [.. rows.Select(r => View(r, role, person))];
    }

    private TaskCommentView View(CommentListRow r, ProjectRole? role, Guid? person)
    {
        var mine = r.Source == TaskSources.Copilot && !r.Deleted && role >= ProjectRole.Write
            && CommentRules.IsAuthor(r.AuthorUserId, r.AuthorPersonId, user.UserId, person);
        return new TaskCommentView(r, mine, mine || (r.Source == TaskSources.Copilot && !r.Deleted && role >= ProjectRole.Admin));
    }
}
