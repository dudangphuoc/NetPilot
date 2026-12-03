using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Sprints;

[RequiresPermission("tasks.write")]
public sealed record CloseTaskSprintCommand(Guid WorkspaceId, Guid SprintId) : ICommand<SprintRow>;

public sealed class CloseTaskSprintCommandHandler(IWriteSession db, IClock clock, ProjectAccess access) : ICommandHandler<CloseTaskSprintCommand, SprintRow>
{
    public async ValueTask<SprintRow> Handle(CloseTaskSprintCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var changed = await db.CloseSprintAsync(c.WorkspaceId, c.SprintId, clock.UtcNow, ct);
        var row = await db.GetSprintAsync(c.WorkspaceId, c.SprintId, ct) ?? throw SprintRules.NotFound();
        return changed == 0 ? throw SprintRules.AlreadyClosed() : row;
    }
}
