using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Workflows;

[Access(AccessKind.Authenticated)]
public sealed record SaveProjectWorkflowDefinitionCommand(Guid ProjectId, List<FieldOptionInput> Statuses, List<WorkflowLink> Transitions,
    List<WorkflowRule> Rules, List<WorkflowStatusMove> Moves) : ICommand<WorkflowDefinition>;

public sealed class SaveProjectWorkflowDefinitionCommandHandler(IWriteSession db, IClock clock, ProjectAccess access, TaskNotifier notifier)
    : ICommandHandler<SaveProjectWorkflowDefinitionCommand, WorkflowDefinition>
{
    public async ValueTask<WorkflowDefinition> Handle(SaveProjectWorkflowDefinitionCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var before = await WorkflowDefinitionReader.ReadAsync(db, project, ct);
        var statuses = WorkflowDefinitionRules.Statuses(c.Statuses, before.Statuses);
        WorkflowDefinitionRules.Check(c, statuses.Count);
        var ids = statuses.Select(s => s.Id ?? Ids.New()).ToArray();
        var remap = WorkflowDefinitionRules.Remap(before, statuses, ids, c.Moves);
        var (ws, now) = (project.WorkspaceId, clock.UtcNow);
        var fieldId = before.StatusFieldId ?? await CreateStatusFieldAsync(project, now, ct);
        if (remap.Count > 0)
            await db.WorkflowRemapItemsAsync(ws, project.Id, [.. remap.Select(m => m.Old)], [.. remap.Select(m => m.New)], [.. remap.Select(m => m.Category)], now, ct);
        await db.FieldOptionsReplaceAsync(ws, fieldId, ids, [.. statuses.Select(s => s.Name)], [.. statuses.Select(s => s.Color ?? "gray")],
            [.. statuses.Select(s => s.Category)], ct);
        await db.WorkflowTransitionsReplaceAsync(ws, project.Id, [.. c.Transitions.Select(t => ids[t.From])], [.. c.Transitions.Select(t => ids[t.To])], ct);
        await db.WorkflowRulesReplaceAsync(ws, project.Id, fieldId, [.. c.Rules.Select(_ => Ids.New())], [.. c.Rules.Select(r => r.Trigger)],
            [.. c.Rules.Select(r => ids[r.To])], now, ct);
        foreach (var kind in (string[])["field", "workflow", "item"]) await notifier.NotifyAsync(db, ws.ToString(), "", kind, ct);
        return await WorkflowDefinitionReader.ReadAsync(db, project, ct);
    }

    private async Task<Guid> CreateStatusFieldAsync(ProjectDetailRow project, DateTimeOffset now, CancellationToken ct)
    {
        var id = Ids.New();
        await FieldRules.RequireFreeNameAsync(db, project, "Status", id, ct);
        await db.FieldInsertAsync(id, project.WorkspaceId, project.Id, "Status", FieldKinds.Status, "{}", now, ct);
        return id;
    }
}
