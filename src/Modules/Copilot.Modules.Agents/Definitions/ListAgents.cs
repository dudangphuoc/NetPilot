using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Definitions;

/// <summary>Agents of a workspace with their published and draft versions.</summary>
[RequiresPermission("workspace.read")]
public sealed record ListAgentsQuery(Guid WorkspaceId) : IQuery<List<AgentSummaryRow>>;

/// <summary>Handles <see cref="ListAgentsQuery"/>.</summary>
public sealed class ListAgentsQueryHandler(IReadSession db) : IQueryHandler<ListAgentsQuery, List<AgentSummaryRow>>
{
    public async ValueTask<List<AgentSummaryRow>> Handle(ListAgentsQuery q, CancellationToken ct) => await db.ListAgentsAsync(q.WorkspaceId, ct);
}
