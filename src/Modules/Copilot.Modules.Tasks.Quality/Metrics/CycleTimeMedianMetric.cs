using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Quality.Metrics;

public sealed class CycleTimeMedianMetric(DoneTaskFacts facts) : ITaskMetricProvider
{
    public async ValueTask<IReadOnlyList<TaskMetricValue>> ComputeAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct)
    {
        var rows = await facts.LoadAsync(workspaceId, personId, month, ct);
        return [.. rows.Where(r => r.InProgressAt is not null).GroupBy(r => r.PersonId).Select(g =>
        {
            var hours = g.Select(r => (decimal)(r.DoneAt - r.InProgressAt!.Value).TotalSeconds / 3600m).Order().ToArray();
            return new TaskMetricValue(QualityMetrics.CycleTimeMedianHours, g.Key, QualityMonths.Of(month), QualityMetrics.Round(Median(hours)), "hours")
                { Sample = hours.Length };
        })];
    }

    private static decimal Median(decimal[] sorted)
    {
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2m;
    }
}
