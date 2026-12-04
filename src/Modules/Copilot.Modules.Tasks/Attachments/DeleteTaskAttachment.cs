using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Attachments;

[Access(AccessKind.Authenticated)]
public sealed record DeleteTaskAttachmentCommand(Guid WorkspaceId, Guid AttachmentId) : ICommand<bool>;

public sealed class DeleteTaskAttachmentCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, TaskNotifier notifier)
    : ICommandHandler<DeleteTaskAttachmentCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteTaskAttachmentCommand c, CancellationToken ct)
    {
        await TaskDetailRoles.RequireAsync(db, access, c.WorkspaceId, ProjectRole.Write, ct);
        var row = await db.AttachmentGetAsync(c.WorkspaceId, c.AttachmentId, ct)
            ?? throw new NotFoundException("TASKS_ATTACHMENT_NOT_FOUND", "No such attachment");
        if (row.CreatedBy != user.UserId && !await TaskDetailRoles.IsAdminAsync(db, user, c.WorkspaceId, ct))
            throw new ForbiddenException("TASKS_PROJECT_ROLE", "Only the person who attached the file or a project admin can remove it");
        await db.AttachmentDeleteAsync(c.WorkspaceId, c.AttachmentId, clock.UtcNow, ct);
        await notifier.NotifyAsync(db, c.WorkspaceId.ToString(), row.ItemId.ToString(), "item", ct);
        return true;
    }
}
