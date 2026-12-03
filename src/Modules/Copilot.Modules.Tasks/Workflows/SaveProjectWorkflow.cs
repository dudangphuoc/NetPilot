using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Workflows;

[Access(AccessKind.Authenticated)]
public sealed record SaveProjectWorkflowCommand(Guid ProjectId, string Trigger, Guid FieldId, Guid OptionId, bool Enabled) : ICommand<ProjectWorkflow>;

public sealed class SaveProjectWorkflowCommandHandler(IWriteSession db, IClock clock, ProjectAccess access, TaskNotifier notifier)
    : ICommandHandler<SaveProjectWorkflowCommand, ProjectWorkflow>
{
    public async ValueTask<ProjectWorkflow> Handle(SaveProjectWorkflowCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var trigger = (c.Trigger ?? "").Trim();
        if (!WorkflowTriggers.All.Contains(trigger)) throw FieldRules.Invalid("trigger", $"One of {string.Join(", ", WorkflowTriggers.All)}");
        var field = await FieldRules.RequireAsync(db, project, c.FieldId, ct);
        if (!await OptionBelongsAsync(project.WorkspaceId, field, c.OptionId, ct))
            throw FieldRules.Invalid("option_id", "Not an option (or iteration) of this field");
        await db.WorkflowUpsertAsync(Ids.New(), project.WorkspaceId, project.Id, trigger, field.Id, c.OptionId, c.Enabled, clock.UtcNow, ct);
        var saved = await db.WorkflowListAsync(project.WorkspaceId, project.Id, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "workflow", ct);
        return saved.Single(w => w.Trigger == trigger);
    }

    private async Task<bool> OptionBelongsAsync(Guid ws, FieldRow field, Guid optionId, CancellationToken ct) => field.Kind switch
    {
        FieldKinds.Status or FieldKinds.SingleSelect => (await db.FieldOptionGetAsync(ws, optionId, ct))?.FieldId == field.Id,
        FieldKinds.Iteration => (await db.GetSprintAsync(ws, optionId, ct))?.FieldId == field.Id,
        _ => throw FieldRules.Invalid("field_id", "Workflows set a status, single select or iteration field"),
    };
}
