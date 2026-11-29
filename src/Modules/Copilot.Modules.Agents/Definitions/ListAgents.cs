using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Definitions;

[RequiresPermission("workspace.read")]
public sealed record ListAgentsQuery(Guid WorkspaceId) : IQuery<List<AgentSummaryRow>>;

public sealed class ListAgentsQueryHandler(IReadSession db) : IQueryHandler<ListAgentsQuery, List<AgentSummaryRow>>
{
    public async ValueTask<List<AgentSummaryRow>> Handle(ListAgentsQuery q, CancellationToken ct) => await db.ListAgentsAsync(q.WorkspaceId, ct);
}
