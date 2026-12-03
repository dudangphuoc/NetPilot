using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Quality.Metrics;
using Copilot.Modules.Tasks.Quality.Persistence;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

[RequiresPermission("tasks.admin")]
public sealed record DeleteTaskQualityCommand(Guid WorkspaceId, DateOnly BeforeMonth) : ICommand<int>;

public sealed class DeleteTaskQualityCommandHandler(IWriteSession db, TaskPolicies policies) : ICommandHandler<DeleteTaskQualityCommand, int>
{
    public async ValueTask<int> Handle(DeleteTaskQualityCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Quality, ct);
        return await db.DeleteSnapshotsBeforeAsync(c.WorkspaceId, QualityMonths.Of(c.BeforeMonth), ct);
    }
}
