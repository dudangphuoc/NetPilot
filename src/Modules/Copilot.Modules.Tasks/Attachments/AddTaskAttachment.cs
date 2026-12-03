using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Attachments;

[Access(AccessKind.Authenticated)]
public sealed record AddTaskAttachmentCommand(Guid WorkspaceId, Guid ItemId, Guid FileId, bool Inline) : ICommand<AttachmentView>;

public sealed class AddTaskAttachmentCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, TaskNotifier notifier,
    FileStore files) : ICommandHandler<AddTaskAttachmentCommand, AttachmentView>
{
    public async ValueTask<AttachmentView> Handle(AddTaskAttachmentCommand c, CancellationToken ct)
    {
        await TaskDetailRoles.RequireAsync(db, access, c.WorkspaceId, ProjectRole.Write, ct);
        _ = await db.LockItemAsync(c.WorkspaceId, c.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var file = await files.InfoInWorkspaceAsync(c.WorkspaceId, c.FileId, ct)
            ?? throw new NotFoundException("TASKS_ATTACHMENT_FILE_NOT_FOUND", "No such file in this project; upload it to the project workspace first");
        if (file.SizeBytes > TaskAttachments.MaxBytes)
            throw new InvalidArgumentException("TASKS_ATTACHMENT_TOO_LARGE", $"An attachment can be at most {TaskAttachments.MaxBytes / 1024 / 1024} MB");
        if (await db.AttachmentCountAsync(c.WorkspaceId, c.ItemId, ct) >= TaskAttachments.MaxPerItem)
            throw new PreconditionException("TASKS_ATTACHMENT_LIMIT", $"A task can have at most {TaskAttachments.MaxPerItem} attachments");
        var (id, now) = (Ids.New(), clock.UtcNow);
        await db.AttachmentInsertAsync(id, c.WorkspaceId, c.ItemId, file.Id, file.Name, file.MediaType, file.SizeBytes, c.Inline, user.UserId, now, ct);
        await notifier.NotifyAsync(db, c.WorkspaceId.ToString(), c.ItemId.ToString(), "item", ct);
        return new AttachmentView(new AttachmentRow(id, c.ItemId, file.Id, file.Name, file.MediaType, file.SizeBytes, c.Inline, user.UserId, now), true);
    }
}
