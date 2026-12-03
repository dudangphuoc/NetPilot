using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Sprints;

[RequiresPermission("tasks.write")]
public sealed record CreateTaskSprintCommand(Guid WorkspaceId, Guid? ProjectId, string Name, DateOnly StartsOn, DateOnly EndsOn, string? State)
    : ICommand<SprintRow>;

public sealed class CreateTaskSprintCommandHandler(IWriteSession db, IClock clock, ProjectAccess access) : ICommandHandler<CreateTaskSprintCommand, SprintRow>
{
    public async ValueTask<SprintRow> Handle(CreateTaskSprintCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var (name, state) = SprintRules.Normalize(c.Name, c.StartsOn, c.EndsOn, c.State);
        if (c.ProjectId is { } project && !await db.ItemRefsExistAsync(c.WorkspaceId, project, null, ct))
            throw new ValidationException(new Dictionary<string, string> { ["project_id"] = "Project does not belong to this workspace" });
        var id = Ids.New();
        await db.InsertSprintAsync(id, c.WorkspaceId, c.ProjectId, name, c.StartsOn, c.EndsOn, state, clock.UtcNow, ct);
        return await db.GetSprintAsync(c.WorkspaceId, id, ct) ?? throw SprintRules.NotFound();
    }
}
