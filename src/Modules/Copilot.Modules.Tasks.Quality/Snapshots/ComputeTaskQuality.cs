using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Quality.Metrics;
using Copilot.Modules.Tasks.Quality.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

[RequiresPermission("tasks.admin")]
public sealed record ComputeTaskQualityCommand(Guid WorkspaceId, DateOnly Month) : ICommand<TaskQualityComputed>;

public sealed class ComputeTaskQualityCommandHandler(IWriteSession db, TaskPolicies policies, IEnumerable<ITaskMetricProvider> providers, IClock clock)
    : ICommandHandler<ComputeTaskQualityCommand, TaskQualityComputed>
{
    public async ValueTask<TaskQualityComputed> Handle(ComputeTaskQualityCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Quality, ct);
        var now = clock.UtcNow;
        var month = QualityMonths.Of(c.Month);
        if (month > QualityMonths.Of(now))
            throw new ValidationException(new Dictionary<string, string> { ["month"] = "Cannot compute a month that has not started" });
        await db.LockQualityMonthAsync(c.WorkspaceId, month, ct);
        List<TaskMetricValue> values = [];
        foreach (var provider in providers)
            values.AddRange((await provider.ComputeAsync(c.WorkspaceId, null, month, ct)).Where(v => v.Sample > 0 && v.Month == month));
        await db.DeleteMonthSnapshotsAsync(c.WorkspaceId, month, ct);
        await db.InsertSnapshotsAsync(c.WorkspaceId, month, [.. values.Select(v => v.PersonId)], [.. values.Select(v => v.Metric)],
            [.. values.Select(v => v.Value)], [.. values.Select(v => v.Sample)], now, ct);
        return new TaskQualityComputed(month, values.Count, values.Select(v => v.PersonId).Distinct().Count(), now);
    }
}
