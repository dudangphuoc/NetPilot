using Copilot.Data;
using Copilot.Modules.Tasks.Quality.Persistence;

namespace Copilot.Modules.Tasks.Quality.Metrics;

public sealed class DoneTaskFacts(IReadSession db)
{
    private readonly Dictionary<(Guid, Guid?, DateOnly), List<DoneTaskRow>> _loaded = [];

    public async ValueTask<List<DoneTaskRow>> LoadAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct)
    {
        var key = (workspaceId, personId, QualityMonths.Of(month));
        if (_loaded.TryGetValue(key, out var rows)) return rows;
        var (from, to) = QualityMonths.Range(month);
        rows = await db.ListDoneTaskFactsAsync(workspaceId, personId, from, to, ct);
        _loaded[key] = rows;
        return rows;
    }
}
