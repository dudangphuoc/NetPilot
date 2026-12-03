using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Quality.Metrics;

public sealed class ReopenRateMetric(DoneTaskFacts facts) : ITaskMetricProvider
{
    public async ValueTask<IReadOnlyList<TaskMetricValue>> ComputeAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct)
    {
        var rows = await facts.LoadAsync(workspaceId, personId, month, ct);
        return [.. rows.GroupBy(r => r.PersonId).Select(g =>
        {
            var (reopened, total) = (g.Count(r => r.Reopened), g.Count());
            return new TaskMetricValue(QualityMetrics.ReopenRate, g.Key, QualityMonths.Of(month), QualityMetrics.Ratio(reopened, total), "ratio") { Sample = total };
        })];
    }
}
