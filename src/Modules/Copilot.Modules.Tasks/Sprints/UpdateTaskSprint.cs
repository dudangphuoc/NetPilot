using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Sprints;

[RequiresPermission("tasks.write")]
public sealed record UpdateTaskSprintCommand(Guid WorkspaceId, Guid SprintId, string Name, DateOnly StartsOn, DateOnly EndsOn, string State)
    : ICommand<SprintRow>;

public sealed class UpdateTaskSprintCommandHandler(IWriteSession db, IClock clock, TaskPolicies policies) : ICommandHandler<UpdateTaskSprintCommand, SprintRow>
{
    public async ValueTask<SprintRow> Handle(UpdateTaskSprintCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Core, ct);
        var (name, state) = SprintRules.Normalize(c.Name, c.StartsOn, c.EndsOn, c.State);
        var changed = await db.UpdateSprintAsync(c.WorkspaceId, c.SprintId, name, c.StartsOn, c.EndsOn, state, clock.UtcNow, ct);
        var row = await db.GetSprintAsync(c.WorkspaceId, c.SprintId, ct) ?? throw SprintRules.NotFound();
        return changed == 0 ? throw SprintRules.AlreadyClosed() : row;
    }
}
