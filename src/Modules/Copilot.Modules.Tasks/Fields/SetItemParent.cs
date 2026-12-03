using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

[Access(AccessKind.Authenticated)]
public sealed record SetItemParentCommand(Guid ProjectId, Guid ItemId, Guid? ParentId) : ICommand<ItemRow>;

public sealed class SetItemParentCommandHandler(IWriteSession db, ICurrentUser user, ProjectAccess access, ItemWriter writer)
    : ICommandHandler<SetItemParentCommand, ItemRow>
{
    public async ValueTask<ItemRow> Handle(SetItemParentCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var ws = project.WorkspaceId;
        var item = await db.GetItemAsync(ws, c.ItemId, ct);
        if (item is null || item.ProjectId != project.Id) throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        if (c.ParentId is { } parentId)
        {
            var parent = await db.GetItemAsync(ws, parentId, ct);
            if (parent is null || parent.ProjectId != project.Id) throw FieldRules.Invalid("parent_id", "The parent must be a task of the same project");
            if (await db.FieldParentCycleAsync(ws, item.Id, parentId, ct)) throw FieldRules.Invalid("parent_id", "A task cannot be its own ancestor");
        }
        var actor = user.UserId is { } u ? await db.FindPersonByUserAsync(ws, u, ct) : null;
        await writer.SetParentAsync(ws, item.Id, c.ParentId, TaskSources.Copilot, actor, ct);
        return await db.GetItemAsync(ws, item.Id, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }
}
