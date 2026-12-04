using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Workflows;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Items;

public sealed class ItemWriter(IWriteSession db, IClock clock, IEnumerable<ITaskSyncTarget> targets, IEnumerable<ITaskTimelineSink> sinks,
    WorkflowEngine workflows, TaskNotifier notifier)
{
    public async Task<TaskItemChange> CreateAsync(TaskItemDraft d, string source, CancellationToken ct)
    {
        RequireWritable(source);
        await RequireRefsAsync(d.WorkspaceId, d.ProjectId, d.AssigneePersonId, ct);
        if (d.SprintId is { } sprint) await RequireSprintAsync(d.WorkspaceId, sprint, d.ProjectId, ct);
        var at = d.At ?? clock.UtcNow;
        var id = Ids.New();
        var key = d.Key ?? await NextKeyAsync(d.WorkspaceId, d.ProjectId, ct);
        if (d.Key is not null) await ReserveKeyAsync(d.WorkspaceId, d.Key.Trim(), id, ct);
        var row = ItemRules.Normalize(new ItemRow(id, d.WorkspaceId, d.ProjectId, key, d.Title, d.Description, d.Status, d.StatusCategory,
            d.AssigneePersonId, d.ReporterPersonId, d.Priority, d.DueAt, d.EstimateSeconds, d.StoryPoints, d.Labels, null, at, at, 1, d.SprintId));
        row = await StatusOptionAsync(row, source, true, ct);
        await KeyGuard.RunAsync(() => db.InsertItemAsync(row.Id, row.WorkspaceId, row.ProjectId, row.Key, row.Title, row.Description, row.Status, row.StatusCategory,
            row.AssigneePersonId, row.ReporterPersonId, row.Priority, row.DueAt, row.EstimateSeconds, row.StoryPoints, row.Labels, row.SprintId, at, ct));
        var change = await RecordAsync(ItemDiff.Compute(null, row), row, true, source, d.ActorPersonId, at, ct);
        if (row.ProjectId is not null) await FireWorkflowAsync(row.WorkspaceId, row.Id, WorkflowTriggers.ItemAdded, ct);
        return change;
    }

    public Task<TaskItemChange?> ApplyAsync(TaskItemPatch patch, string source, CancellationToken ct) => ApplyAsync(patch, source, false, ct);

    public async Task FireWorkflowAsync(Guid workspaceId, Guid itemId, string trigger, CancellationToken ct)
    {
        var step = await workflows.StepAsync(workspaceId, itemId, trigger, ct);
        if (step?.Fields is { } fields) await ApplyAsync(new TaskItemPatch(workspaceId, itemId, fields), TaskSources.Copilot, true, ct);
        if (step?.Value is { } value) await ApplyFieldValueAsync(workspaceId, itemId, value.FieldId, value, TaskSources.Copilot, null, ct);
    }

    private async Task<TaskItemChange?> ApplyAsync(TaskItemPatch patch, string source, bool fromWorkflow, CancellationToken ct)
    {
        RequireWritable(source);
        var current = await db.LockItemAsync(patch.WorkspaceId, patch.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        if (patch.ExpectedVersion is { } expected && expected != current.Version) throw new ConcurrencyConflictException();
        var next = await DetachForeignSprintAsync(current, ItemRules.NormalizePatch(current, patch.Fields), ct);
        if (next.Status != current.Status || next.ProjectId != current.ProjectId) next = await StatusOptionAsync(next, source, false, ct);
        if (!fromWorkflow) await RequireTransitionAsync(current, next, source, ct);
        var fields = ItemDiff.Compute(current, next);
        if (fields.Count == 0) return null;
        if (next.ProjectId != current.ProjectId || next.AssigneePersonId != current.AssigneePersonId)
            await RequireRefsAsync(next.WorkspaceId, next.ProjectId, next.AssigneePersonId, ct);
        if (next.SprintId != current.SprintId && next.SprintId is { } sprint) await RequireSprintAsync(next.WorkspaceId, sprint, next.ProjectId, ct);
        if (next.Key != current.Key) await ReserveKeyAsync(next.WorkspaceId, next.Key, next.Id, ct);
        var at = patch.At ?? clock.UtcNow;
        var updated = await KeyGuard.RunAsync(() => db.UpdateItemAsync(next.WorkspaceId, next.Id, current.Version, next.Key, next.ProjectId, next.Title, next.Description, next.Status,
            next.StatusCategory, next.AssigneePersonId, next.Priority, next.DueAt, next.EstimateSeconds, next.StoryPoints, next.Labels, next.DeletedRemoteAt,
            next.SprintId, at, ct));
        if (updated == 0) throw new ConcurrencyConflictException();
        var change = await RecordAsync(fields, next with { Version = current.Version + 1, UpdatedAt = at }, false, source, patch.ActorPersonId, at, ct);
        if (!fromWorkflow && next.ProjectId is not null && WorkflowTriggers.ForStatus(current.StatusCategory, next.StatusCategory) is { } trigger)
            await FireWorkflowAsync(next.WorkspaceId, next.Id, trigger, ct);
        return change;
    }

    public async Task ApplyFieldValueAsync(Guid workspaceId, Guid itemId, Guid fieldId, FieldValueRow? value, string source, Guid? actor, CancellationToken ct)
    {
        RequireWritable(source);
        _ = await db.LockItemAsync(workspaceId, itemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var old = await db.FieldValueGetAsync(workspaceId, itemId, fieldId, ct);
        var (oldJson, newJson) = (FieldValueJson.Of(old), FieldValueJson.Of(value));
        if (oldJson == newJson) return;
        var at = clock.UtcNow;
        if (value is null) await db.FieldValueDeleteAsync(workspaceId, itemId, fieldId, ct);
        else await db.FieldValueUpsertAsync(workspaceId, itemId, fieldId, value.TextValue, value.NumberValue, value.DateValue, value.OptionId, at, ct);
        await db.InsertItemEventsAsync(workspaceId, itemId, [Ids.New()], [$"field:{fieldId}"], [oldJson], [newJson], source, actor, at, ct);
        await notifier.NotifyAsync(db, workspaceId.ToString(), itemId.ToString(), "item", ct);
    }

    public async Task SetParentAsync(Guid workspaceId, Guid itemId, Guid? parentId, string source, Guid? actor, CancellationToken ct)
    {
        RequireWritable(source);
        _ = await db.LockItemAsync(workspaceId, itemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var old = await db.FieldItemParentAsync(workspaceId, itemId, ct);
        if (old == parentId) return;
        var at = clock.UtcNow;
        await db.FieldSetParentAsync(workspaceId, itemId, parentId, at, ct);
        await db.InsertItemEventsAsync(workspaceId, itemId, [Ids.New()], ["parent_id"], [TasksJson.Of(old)], [TasksJson.Of(parentId)], source, actor, at, ct);
        await notifier.NotifyAsync(db, workspaceId.ToString(), itemId.ToString(), "item", ct);
    }

    private async Task<ItemRow> StatusOptionAsync(ItemRow row, string source, bool created, CancellationToken ct)
    {
        if (source != TaskSources.Copilot || row.ProjectId is not { } project) return row;
        var s = await db.FieldStatusOptionAsync(row.WorkspaceId, project, row.Status, ct);
        if (s is not { HasOptions: true }) return row;
        if (s.Name is { } name) return row with { Status = name, StatusCategory = s.Category ?? row.StatusCategory };
        if (created && row.Status == ItemRules.DefaultStatus && s.FirstName is { } first)
            return row with { Status = first, StatusCategory = s.FirstCategory ?? row.StatusCategory };
        throw new ValidationException(new Dictionary<string, string> { ["status"] = "Not an option of the project's Status field" });
    }

    private async Task RequireTransitionAsync(ItemRow current, ItemRow next, string source, CancellationToken ct)
    {
        if (source != TaskSources.Copilot || next.Status == current.Status || next.ProjectId != current.ProjectId || next.ProjectId is not { } project) return;
        if (!await db.WorkflowTransitionAllowedAsync(next.WorkspaceId, project, current.Status, next.Status, ct))
            throw new ForbiddenException("TASKS_WORKFLOW_TRANSITION", $"The project workflow does not allow moving from \"{current.Status}\" to \"{next.Status}\"");
    }

    private async Task<TaskItemChange> RecordAsync(List<TaskFieldChange> fields, ItemRow row, bool created, string source, Guid? actor, DateTimeOffset at,
        CancellationToken ct)
    {
        await db.InsertItemEventsAsync(row.WorkspaceId, row.Id, [.. fields.Select(_ => Ids.New())], [.. fields.Select(f => f.Field)],
            [.. fields.Select(f => f.OldJson)], [.. fields.Select(f => f.NewJson)], source, actor, at, ct);
        await notifier.NotifyAsync(db, row.WorkspaceId.ToString(), row.Id.ToString(), "item", ct);
        var change = new TaskItemChange(row.WorkspaceId, row.Id, row.ProjectId, row.Key, row.Title, row.Version, created, fields, actor, at);
        foreach (var target in targets) await target.EnqueueAsync(change, source, ct);
        var reference = TasksJson.Of(new TaskTimelineRef(row.Id, row.Key, row.Version, [.. fields.Select(f => f.Field)]));
        var body = created ? $"**{row.Key}** {row.Title}: created" : $"**{row.Key}** {row.Title}: {string.Join(", ", fields.Select(f => f.Field))}";
        var kind = created ? "task.created" : fields.Any(f => f.Field == "sprint_id") ? "task.sprint_changed" : "task.updated";
        foreach (var sink in sinks) await sink.AppendAsync(db, row.WorkspaceId, row.ProjectId, row.Id, kind, reference, body, actor, at, ct);
        return change;
    }

    private async Task<string> NextKeyAsync(Guid workspaceId, Guid? projectId, CancellationToken ct)
    {
        var prefix = projectId is { } p
            ? await db.GetProjectKeyAsync(workspaceId, p, ct) ?? throw new NotFoundException("TASKS_PROJECT_NOT_FOUND", "No such project")
            : "T";
        return $"{prefix}-{await db.NextItemNumberAsync(workspaceId, prefix, ct)}";
    }

    private async Task ReserveKeyAsync(Guid workspaceId, string key, Guid itemId, CancellationToken ct)
    {
        if (await db.ItemKeyTakenAsync(workspaceId, key, itemId, ct)) throw KeyGuard.Taken(key);
        if (KeyGuard.Split(key) is { } parts) await db.BumpKeyCounterAsync(workspaceId, parts.Prefix, parts.Number, ct);
    }

    private async Task RequireRefsAsync(Guid workspaceId, Guid? projectId, Guid? assigneePersonId, CancellationToken ct)
    {
        if (!await db.ItemRefsExistAsync(workspaceId, projectId, assigneePersonId, ct))
            throw new ValidationException(new Dictionary<string, string> { ["refs"] = "Project or assignee does not belong to this workspace" });
    }

    private async Task<ItemRow> DetachForeignSprintAsync(ItemRow current, ItemRow next, CancellationToken ct)
    {
        if (next.ProjectId == current.ProjectId || next.SprintId != current.SprintId || next.SprintId is not { } sprintId) return next;
        var sprint = await db.GetSprintAsync(next.WorkspaceId, sprintId, ct);
        return sprint is { ProjectId: { } owner } && owner != next.ProjectId ? next with { SprintId = null } : next;
    }

    private async Task RequireSprintAsync(Guid workspaceId, Guid sprintId, Guid? projectId, CancellationToken ct)
    {
        if (!await db.SprintAssignableAsync(workspaceId, sprintId, projectId, ct))
            throw new ValidationException(new Dictionary<string, string> { ["sprint_id"] = "Sprint is not open in this workspace or belongs to another project" });
    }

    private void RequireWritable(string source)
    {
        if (!TaskSources.IsKnown(source)) throw new ArgumentOutOfRangeException(nameof(source), source, "Unknown task source");
        if (!db.InTransaction) throw new InvalidOperationException("ItemWriter must run inside an open write transaction");
    }
}
