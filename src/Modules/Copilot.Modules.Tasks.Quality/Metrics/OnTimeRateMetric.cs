using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Quality.Persistence;

namespace Copilot.Modules.Tasks.Quality.Metrics;

public sealed class OnTimeRateMetric(DoneTaskFacts facts) : ITaskMetricProvider
{
    public async ValueTask<IReadOnlyList<TaskMetricValue>> ComputeAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct)
    {
        var rows = await facts.LoadAsync(workspaceId, personId, month, ct);
        return [.. rows.Where(r => r.DueAt is not null).GroupBy(r => r.PersonId).Select(g =>
        {
            var (onTime, total) = (g.Count(OnTime), g.Count());
            return new TaskMetricValue(QualityMetrics.OnTimeRate, g.Key, QualityMonths.Of(month), QualityMetrics.Ratio(onTime, total), "ratio") { Sample = total };
        })];
    }

    private static bool OnTime(DoneTaskRow row)
    {
        var due = row.DueAt!.Value.ToUniversalTime();
        return due.TimeOfDay == TimeSpan.Zero ? row.DoneAt < due.AddDays(1) : row.DoneAt <= due;
    }
}
