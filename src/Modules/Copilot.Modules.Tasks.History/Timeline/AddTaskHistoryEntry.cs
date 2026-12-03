using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.History.Timeline;

[RequiresPermission("tasks.write")]
public sealed record AddTaskHistoryEntryCommand(Guid WorkspaceId, string Kind, string Body, Guid? ProjectId, Guid? ItemId) : ICommand<EntryRow>;

public sealed class AddTaskHistoryEntryCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, IClock clock)
    : ICommandHandler<AddTaskHistoryEntryCommand, EntryRow>
{
    public async ValueTask<EntryRow> Handle(AddTaskHistoryEntryCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.History, ct);
        var (kind, body) = (HistoryKinds.RequireManual(c.Kind), HistoryKinds.RequireBody(c.Body));
        var projectId = await ResolveProjectAsync(c, ct);
        var userId = user.RequireUser();
        var person = await db.FindPersonByUserAsync(c.WorkspaceId, userId, ct);
        var id = Ids.New();
        await db.InsertEntryAsync(id, c.WorkspaceId, projectId, c.ItemId, kind, "{}", body, person, userId, clock.UtcNow, true, ct);
        return await db.GetEntryAsync(c.WorkspaceId, id, ct) ?? throw new NotFoundException("TASKS_HISTORY_ENTRY_NOT_FOUND", "No such history entry");
    }

    private async Task<Guid?> ResolveProjectAsync(AddTaskHistoryEntryCommand c, CancellationToken ct)
    {
        if (c.ItemId is { } itemId)
        {
            var item = await db.GetItemAsync(c.WorkspaceId, itemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
            if (c.ProjectId is { } p && p != item.ProjectId)
                throw new ValidationException(new Dictionary<string, string> { ["project_id"] = "The task belongs to another project" });
            return item.ProjectId;
        }
        if (c.ProjectId is { } projectId && !await db.ItemRefsExistAsync(c.WorkspaceId, projectId, null, ct))
            throw new NotFoundException("TASKS_PROJECT_NOT_FOUND", "No such project");
        return c.ProjectId;
    }
}
