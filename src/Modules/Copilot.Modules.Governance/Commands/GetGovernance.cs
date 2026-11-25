using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Governance.Persistence;

namespace Copilot.Modules.Governance.Commands;

/// <summary>Current policy pack and kill-switch state of a workspace.</summary>
[RequiresPermission("workspace.read")]
public sealed record GetGovernanceQuery(Guid WorkspaceId) : IQuery<GovernanceView>;

/// <summary>Handles <see cref="GetGovernanceQuery"/>.</summary>
public sealed class GetGovernanceQueryHandler(IReadSession db) : IQueryHandler<GetGovernanceQuery, GovernanceView>
{
    public async ValueTask<GovernanceView> Handle(GetGovernanceQuery q, CancellationToken ct)
    {
        var policy = await db.LatestPolicyAsync(q.WorkspaceId, ct);
        var kill = await db.KillStateAsync(q.WorkspaceId, ct) ?? new KillStateRow(false, false);
        return new GovernanceView(policy?.Version, policy?.Yaml, kill.Workspace, kill.Instance);
    }
}
