using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Quality.Metrics;

public sealed class ChangesRequestedRoundsMetric(IReadSession db, ITaskPrSource prs) : ITaskMetricProvider
{
    public async ValueTask<IReadOnlyList<TaskMetricValue>> ComputeAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct)
    {
        var (from, to) = QualityMonths.Range(month);
        var merged = await prs.ListMergedAsync(workspaceId, from, to, ct);
        if (merged.Count == 0) return [];
        var people = (await db.ListPeopleAsync(workspaceId, ct)).Where(p => p.GithubLogin is not null)
            .ToDictionary(p => p.GithubLogin!, p => p.Id, StringComparer.OrdinalIgnoreCase);
        return [.. merged
            .Select(pr => (Pr: pr, Person: people.TryGetValue(pr.AuthorLogin, out var id) ? id : (Guid?)null))
            .Where(x => x.Person is { } p && (personId is null || p == personId))
            .GroupBy(x => x.Person!.Value)
            .Select(g => new TaskMetricValue(QualityMetrics.ChangesRequestedRoundsAvg, g.Key, QualityMonths.Of(month),
                QualityMetrics.Round((decimal)g.Sum(x => x.Pr.ChangesRequestedRounds) / g.Count()), "rounds") { Sample = g.Count() })];
    }
}
