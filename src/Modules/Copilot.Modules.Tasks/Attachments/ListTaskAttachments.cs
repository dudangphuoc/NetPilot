using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Attachments;

[Access(AccessKind.Authenticated)]
public sealed record ListTaskAttachmentsQuery(Guid WorkspaceId, Guid ItemId) : IQuery<List<AttachmentView>>;

public sealed class ListTaskAttachmentsQueryHandler(IReadSession db, ICurrentUser user, ProjectAccess access)
    : IQueryHandler<ListTaskAttachmentsQuery, List<AttachmentView>>
{
    public async ValueTask<List<AttachmentView>> Handle(ListTaskAttachmentsQuery q, CancellationToken ct)
    {
        await TaskDetailRoles.RequireAsync(db, access, q.WorkspaceId, ProjectRole.Read, ct);
        _ = await db.GetItemAsync(q.WorkspaceId, q.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var admin = await TaskDetailRoles.IsAdminAsync(db, user, q.WorkspaceId, ct);
        var writer = admin || await CanWriteAsync(q.WorkspaceId, ct);
        return [.. (await db.AttachmentListAsync(q.WorkspaceId, q.ItemId, ct)).Select(a => new AttachmentView(a, admin || (writer && a.CreatedBy == user.UserId)))];
    }

    private async Task<bool> CanWriteAsync(Guid workspaceId, CancellationToken ct) =>
        ProjectRoles.Parse((await db.ProjectGetByWorkspaceAsync(workspaceId, user.UserId, ct))?.Role) >= ProjectRole.Write;
}
