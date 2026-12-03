using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Quality.Metrics;

public sealed class OnTimeRateMetric(DoneTaskFacts facts) : ITaskMetricProvider
{
    public async ValueTask<IReadOnlyList<TaskMetricValue>> ComputeAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct)
    {
        var rows = await facts.LoadAsync(workspaceId, personId, month, ct);
        return [.. rows.Where(r => r.DueAt is not null).GroupBy(r => r.PersonId).Select(g =>
        {
            var (onTime, total) = (g.Count(r => r.DoneAt <= r.DueAt!.Value), g.Count());
            return new TaskMetricValue(QualityMetrics.OnTimeRate, g.Key, QualityMonths.Of(month), QualityMetrics.Ratio(onTime, total), "ratio") { Sample = total };
        })];
    }
}
