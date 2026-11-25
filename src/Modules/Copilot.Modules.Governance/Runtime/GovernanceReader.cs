using System.Collections.Concurrent;
using Copilot.Data;
using Copilot.Modules.Governance.Persistence;
using Copilot.Modules.Governance.Policies;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Governance.Runtime;

/// <summary>Current policy and kill switches of a workspace, read per call (a change applies to the next tool call);
/// parsed policies are cached by (workspace, version).</summary>
public sealed class GovernanceReader(IServiceScopeFactory scopes)
{
    private readonly ConcurrentDictionary<(Guid, int), PolicyDocument> _parsed = new();

    public async Task<(PolicyDocument? Policy, KillStateRow Kill)> ReadAsync(Guid? workspaceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var kill = await db.KillStateAsync(workspaceId, ct) ?? new KillStateRow(false, false);
        if (workspaceId is not { } ws || await db.LatestPolicyAsync(ws, ct) is not { } row) return (null, kill);
        return (_parsed.GetOrAdd((ws, row.Version), _ => PolicyYaml.Parse(row.Yaml)), kill);
    }
}
