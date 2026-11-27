using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;

namespace Copilot.Modules.Evals.Cases;

/// <summary>The workspace's eval suite.</summary>
[RequiresPermission("agent.write")]
public sealed record ListCasesQuery(Guid WorkspaceId) : IQuery<List<CaseRow>>;

/// <summary>Handles <see cref="ListCasesQuery"/>.</summary>
public sealed class ListCasesQueryHandler(IReadSession db) : IQueryHandler<ListCasesQuery, List<CaseRow>>
{
    public async ValueTask<List<CaseRow>> Handle(ListCasesQuery q, CancellationToken ct) => await db.ListCasesAsync(q.WorkspaceId, ct);
}
