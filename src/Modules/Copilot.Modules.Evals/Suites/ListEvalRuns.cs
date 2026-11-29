using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;

namespace Copilot.Modules.Evals.Suites;

[RequiresPermission("agent.write")]
public sealed record ListEvalRunsQuery(Guid WorkspaceId, int Limit = 20) : IQuery<List<EvalRunRow>>;

public sealed class ListEvalRunsQueryHandler(IReadSession db) : IQueryHandler<ListEvalRunsQuery, List<EvalRunRow>>
{
    public async ValueTask<List<EvalRunRow>> Handle(ListEvalRunsQuery q, CancellationToken ct) => await db.ListRunsAsync(q.WorkspaceId, Math.Clamp(q.Limit, 1, 100), ct);
}
