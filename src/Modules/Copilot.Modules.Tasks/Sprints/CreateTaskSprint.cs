using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Sprints;

[RequiresPermission("tasks.write")]
public sealed record CreateTaskSprintCommand(Guid WorkspaceId, Guid? ProjectId, string Name, DateOnly StartsOn, DateOnly EndsOn, string? State,
    Guid? FieldId = null) : ICommand<SprintRow>;

public sealed class CreateTaskSprintCommandHandler(IWriteSession db, IClock clock, ProjectAccess access) : ICommandHandler<CreateTaskSprintCommand, SprintRow>
{
    public async ValueTask<SprintRow> Handle(CreateTaskSprintCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var (name, state) = SprintRules.Normalize(c.Name, c.StartsOn, c.EndsOn, c.State);
        if (c.ProjectId is { } project && !await db.ItemRefsExistAsync(c.WorkspaceId, project, null, ct))
            throw new ValidationException(new Dictionary<string, string> { ["project_id"] = "Project does not belong to this workspace" });
        var id = Ids.New();
        var fieldId = await FieldOfAsync(c, ct);
        var days = Math.Clamp(c.EndsOn.DayNumber - c.StartsOn.DayNumber + 1, 1, 365);
        await db.InsertSprintAsync(id, c.WorkspaceId, c.ProjectId, name, c.StartsOn, c.EndsOn, state, clock.UtcNow, fieldId, days, ct);
        return await db.GetSprintAsync(c.WorkspaceId, id, ct) ?? throw SprintRules.NotFound();
    }

    private async Task<Guid?> FieldOfAsync(CreateTaskSprintCommand c, CancellationToken ct)
    {
        if (c.FieldId is not { } fieldId) return null;
        var field = await db.FieldGetAsync(c.WorkspaceId, fieldId, ct);
        return field is { Kind: "iteration" } && field.ProjectId == c.ProjectId
            ? fieldId
            : throw new ValidationException(new Dictionary<string, string> { ["field_id"] = "Not an iteration field of this project" });
    }
}
