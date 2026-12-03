using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

[Access(AccessKind.Authenticated)]
public sealed record SetItemFieldValueCommand(Guid ProjectId, Guid ItemId, Guid FieldId, FieldValueInput Value) : ICommand<ItemRow>;

public sealed class SetItemFieldValueCommandHandler(IWriteSession db, ICurrentUser user, ProjectAccess access, ItemWriter writer)
    : ICommandHandler<SetItemFieldValueCommand, ItemRow>
{
    public async ValueTask<ItemRow> Handle(SetItemFieldValueCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var ws = project.WorkspaceId;
        var item = await db.GetItemAsync(ws, c.ItemId, ct);
        if (item is null || item.ProjectId != project.Id) throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var field = await FieldRules.RequireAsync(db, project, c.FieldId, ct);
        var actor = user.UserId is { } u ? await db.FindPersonByUserAsync(ws, u, ct) : null;
        if (field.Kind is FieldKinds.Status or FieldKinds.Iteration)
            await writer.ApplyAsync(new TaskItemPatch(ws, item.Id, await BoardFieldsAsync(ws, field, c.Value, ct)) { ActorPersonId = actor }, TaskSources.Copilot, ct);
        else
            await writer.ApplyFieldValueAsync(ws, item.Id, field.Id, await ValueAsync(ws, item.Id, field, c.Value, ct), TaskSources.Copilot, actor, ct);
        return await db.GetItemAsync(ws, item.Id, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }

    private async Task<TaskItemFields> BoardFieldsAsync(Guid ws, FieldRow field, FieldValueInput v, CancellationToken ct)
    {
        if (field.Kind == FieldKinds.Iteration)
        {
            if (v.OptionId is not { } sprintId) return v.IsEmpty ? new TaskItemFields { SprintId = new(null) } : throw Wrong("option_id (an iteration id)");
            var sprint = await db.GetSprintAsync(ws, sprintId, ct);
            return sprint?.FieldId == field.Id ? new TaskItemFields { SprintId = new(sprintId) } : throw FieldRules.Invalid("value", "Not an iteration of this field");
        }
        var option = v.OptionId is { } id ? await db.FieldOptionGetAsync(ws, id, ct) : null;
        if (option is null || option.FieldId != field.Id) throw FieldRules.Invalid("value", "Status needs one of its options");
        return new TaskItemFields { Status = option.Name, StatusCategory = option.Category };
    }

    private async Task<FieldValueRow?> ValueAsync(Guid ws, Guid itemId, FieldRow field, FieldValueInput v, CancellationToken ct)
    {
        if (v.IsEmpty) return null;
        return field.Kind switch
        {
            FieldKinds.Text when v is { Text: { } t } => t.Trim().Length is >= 1 and <= 1000 ? new(itemId, field.Id, t.Trim(), null, null, null) : throw FieldRules.Invalid("value", "1–1000 characters"),
            FieldKinds.Number when v.Number is { } n => new(itemId, field.Id, null, decimal.Round(n, 4), null, null),
            FieldKinds.Date when v.Date is { } d => new(itemId, field.Id, null, null, d, null),
            FieldKinds.SingleSelect when v.OptionId is { } o => await db.FieldOptionGetAsync(ws, o, ct) is { } opt && opt.FieldId == field.Id
                ? new(itemId, field.Id, null, null, null, o) : throw FieldRules.Invalid("value", "Not an option of this field"),
            FieldKinds.Text or FieldKinds.Number or FieldKinds.Date or FieldKinds.SingleSelect => throw Wrong(field.Kind),
            _ => throw FieldRules.Invalid("field_id", $"The {field.Kind} field is computed and cannot be set"),
        };
    }

    private static ValidationException Wrong(string expected) => FieldRules.Invalid("value", $"Wrong value type; expected {expected}");
}
