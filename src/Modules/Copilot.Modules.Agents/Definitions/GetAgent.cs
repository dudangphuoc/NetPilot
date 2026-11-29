using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Definitions;

[RequiresPermission("workspace.read")]
public sealed record GetAgentQuery(Guid WorkspaceId, string Ref) : IQuery<AgentVersion>;

public sealed class GetAgentQueryHandler(IReadSession db) : IQueryHandler<GetAgentQuery, AgentVersion>
{
    public async ValueTask<AgentVersion> Handle(GetAgentQuery q, CancellationToken ct)
    {
        var row = await AgentRef.LoadAsync(db, q.WorkspaceId, q.Ref, ct) ?? throw new NotFoundException("AGENT_NOT_FOUND", $"No agent '{q.Ref}'");
        return new AgentVersion(row, AgentRules.Deserialize(row.Spec));
    }
}
