using System.Collections.Concurrent;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Governance.Persistence;
using Copilot.Modules.Governance.Policies;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Governance.Runtime;

/// <summary>Policy (latest, or the version the run's environment pins, C-33) and kill switches of a workspace, read per
/// call (a change applies to the next tool call); parsed policies are cached by (workspace, version).</summary>
public sealed class GovernanceReader(IServiceScopeFactory scopes, IRunEnvironments? environments = null) : IPolicyVersions
{
    private readonly ConcurrentDictionary<(Guid, int), PolicyDocument> _parsed = new();

    public async Task<(PolicyDocument? Policy, KillStateRow Kill)> ReadAsync(Guid? workspaceId, CancellationToken ct, string environment = RunEnvironment.Prod)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var kill = await db.KillStateAsync(workspaceId, ct) ?? new KillStateRow(false, false);
        if (workspaceId is not { } ws) return (null, kill);
        var pinned = environments is null ? null : (await environments.GetAsync(ws, environment, ct)).PolicyVersion;
        var row = pinned is { } v ? await db.PolicyAtAsync(ws, v, ct) ?? await db.LatestPolicyAsync(ws, ct) : await db.LatestPolicyAsync(ws, ct);
        return row is null ? (null, kill) : (_parsed.GetOrAdd((ws, row.Version), _ => PolicyYaml.Parse(row.Yaml)), kill);
    }

    public async ValueTask<int?> LatestAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IReadSession>().LatestPolicyAsync(workspaceId, cancellationToken))?.Version;
    }
}
