using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Prs;

[RequiresPermission("tasks.write")]
public sealed record UnlinkTaskPrCommand(Guid WorkspaceId, Guid ItemId, Guid PrId) : ICommand<List<TaskPrRow>>;

public sealed class UnlinkTaskPrCommandHandler(IWriteSession db, IClock clock, TaskPolicies policies) : ICommandHandler<UnlinkTaskPrCommand, List<TaskPrRow>>
{
    public async ValueTask<List<TaskPrRow>> Handle(UnlinkTaskPrCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.GitHub, ct);
        if (await db.UnlinkPrAsync(c.WorkspaceId, c.ItemId, c.PrId, clock.UtcNow, ct) == 0)
            throw new NotFoundException("TASKS_GITHUB_LINK_NOT_FOUND", "This pull request is not linked to the task");
        return await db.ListItemPrsAsync(c.WorkspaceId, c.ItemId, ct);
    }
}
