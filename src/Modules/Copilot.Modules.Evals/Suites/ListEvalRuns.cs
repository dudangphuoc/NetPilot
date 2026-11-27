using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;

namespace Copilot.Modules.Evals.Suites;

/// <summary>Latest suite runs with per-case results.</summary>
[RequiresPermission("agent.write")]
public sealed record ListEvalRunsQuery(Guid WorkspaceId, int Limit = 20) : IQuery<List<EvalRunRow>>;

/// <summary>Handles <see cref="ListEvalRunsQuery"/>.</summary>
public sealed class ListEvalRunsQueryHandler(IReadSession db) : IQueryHandler<ListEvalRunsQuery, List<EvalRunRow>>
{
    public async ValueTask<List<EvalRunRow>> Handle(ListEvalRunsQuery q, CancellationToken ct) => await db.ListRunsAsync(q.WorkspaceId, Math.Clamp(q.Limit, 1, 100), ct);
}
