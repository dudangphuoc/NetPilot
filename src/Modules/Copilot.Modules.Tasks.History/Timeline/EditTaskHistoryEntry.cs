using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.History.Timeline;

[RequiresPermission("tasks.write")]
public sealed record EditTaskHistoryEntryCommand(Guid WorkspaceId, Guid Id, string Body, int? ExpectedRevision) : ICommand<EntryRow>;

public sealed class EditTaskHistoryEntryCommandHandler(IWriteSession db, ICurrentUser user, WorkspaceAuthorizer auth, TaskPolicies policies, IClock clock)
    : ICommandHandler<EditTaskHistoryEntryCommand, EntryRow>
{
    public async ValueTask<EntryRow> Handle(EditTaskHistoryEntryCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.History, ct);
        var body = HistoryKinds.RequireBody(c.Body);
        var entry = await db.LockEntryAsync(c.WorkspaceId, c.Id, ct) ?? throw new NotFoundException("TASKS_HISTORY_ENTRY_NOT_FOUND", "No such history entry");
        if (!entry.Editable)
            throw new PreconditionException("TASKS_HISTORY_ENTRY_READ_ONLY", "Generated timeline entries cannot be edited; only plan, decision and note can");
        var userId = user.RequireUser();
        if (entry.AuthorUserId != userId && !await auth.HasAsync(c.WorkspaceId, "tasks.admin", ct))
            throw new ForbiddenException("TASKS_HISTORY_NOT_AUTHOR", "Only the author of this entry or a tasks admin may edit it");
        if (c.ExpectedRevision is { } expected && expected != entry.Revision) throw new ConcurrencyConflictException();
        if (body == entry.Body) return entry;
        var now = clock.UtcNow;
        await db.InsertEntryRevisionAsync(Ids.New(), c.WorkspaceId, entry.Id, entry.Revision, entry.Body, userId, now, ct);
        if (await db.UpdateEntryBodyAsync(c.WorkspaceId, entry.Id, entry.Revision, body, now, ct) == 0) throw new ConcurrencyConflictException();
        return await db.GetEntryAsync(c.WorkspaceId, entry.Id, ct) ?? throw new NotFoundException("TASKS_HISTORY_ENTRY_NOT_FOUND", "No such history entry");
    }
}
