using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Journal;

[RequiresPermission("tasks.write")]
public sealed record AddTaskCommentCommand(Guid WorkspaceId, Guid ItemId, string Body) : ICommand<Guid>;

public sealed class AddTaskCommentCommandHandler(IWriteSession db, ICurrentUser user, ProjectAccess access, TaskJournal journal)
    : ICommandHandler<AddTaskCommentCommand, Guid>
{
    public async ValueTask<Guid> Handle(AddTaskCommentCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var body = c.Body.Trim();
        if (body.Length is 0 or > TaskJournal.MaxBody)
            throw new ValidationException(new Dictionary<string, string> { ["body"] = $"1–{TaskJournal.MaxBody} characters" });
        var item = await db.GetItemAsync(c.WorkspaceId, c.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var author = user.UserId is { } u ? await db.FindPersonByUserAsync(c.WorkspaceId, u, ct) : null;
        return await journal.AddCommentAsync(item, author, user.UserId, body, ct);
    }
}
