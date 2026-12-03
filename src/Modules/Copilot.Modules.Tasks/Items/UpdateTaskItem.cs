using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Items;

[RequiresPermission("tasks.write")]
public sealed record UpdateTaskItemCommand(Guid WorkspaceId, Guid ItemId, int? ExpectedVersion, TaskItemFields Fields) : ICommand<ItemRow>;

public sealed class UpdateTaskItemCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, ItemWriter writer)
    : ICommandHandler<UpdateTaskItemCommand, ItemRow>
{
    public async ValueTask<ItemRow> Handle(UpdateTaskItemCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Core, ct);
        if (c.Fields.DeletedRemoteAt is not null || c.Fields.Key is not null)
            throw new ValidationException(new Dictionary<string, string> { [c.Fields.Key is null ? "deleted_remote_at" : "key"] = "Set only by synchronisation" });
        var actor = user.UserId is { } u ? await db.FindPersonByUserAsync(c.WorkspaceId, u, ct) : null;
        await writer.ApplyAsync(new TaskItemPatch(c.WorkspaceId, c.ItemId, c.Fields) { ExpectedVersion = c.ExpectedVersion, ActorPersonId = actor },
            TaskSources.Copilot, ct);
        return await db.GetItemAsync(c.WorkspaceId, c.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }
}
