using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

[Access(AccessKind.Authenticated)]
public sealed record SetSprintGoalCommand(Guid ProjectId, Guid SprintId, string Goal) : ICommand<string>;

public sealed class SetSprintGoalCommandHandler(IWriteSession db, ProjectAccess access, IClock clock) : ICommandHandler<SetSprintGoalCommand, string>
{
    public async ValueTask<string> Handle(SetSprintGoalCommand c, CancellationToken ct)
    {
        var goal = (c.Goal ?? "").Trim();
        if (goal.Length > 2000) throw new ValidationException(new Dictionary<string, string> { ["goal"] = "At most 2000 characters" });
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var changed = await db.SprintGoalUpdateAsync(project.WorkspaceId, project.Id, c.SprintId, goal, clock.UtcNow, ct);
        return changed == 1 ? goal : throw new NotFoundException("TASKS_SPRINT_NOT_FOUND", "No such sprint in the project");
    }
}
