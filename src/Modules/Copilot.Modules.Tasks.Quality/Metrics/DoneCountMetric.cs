using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Quality.Metrics;

public sealed class DoneCountMetric(DoneTaskFacts facts) : ITaskMetricProvider
{
    public async ValueTask<IReadOnlyList<TaskMetricValue>> ComputeAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct)
    {
        var rows = await facts.LoadAsync(workspaceId, personId, month, ct);
        return [.. rows.GroupBy(r => r.PersonId).Select(g =>
            new TaskMetricValue(QualityMetrics.DoneCount, g.Key, QualityMonths.Of(month), g.Count(), "count") { Sample = g.Count() })];
    }
}
