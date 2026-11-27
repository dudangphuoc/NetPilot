using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Identity.Access;

/// <summary>The role → permission matrix from iam.role_permissions, cached 30 s per node and refreshed at once after a
/// change on this node.</summary>
public sealed class RoleMatrix(IServiceScopeFactory scopes, IClock clock)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);
    private Dictionary<string, HashSet<string>> _grants = [];
    private DateTimeOffset _loaded = DateTimeOffset.MinValue;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task<bool> GrantsAsync(string role, string permission, CancellationToken ct) =>
        (await SnapshotAsync(ct)).TryGetValue(role, out var p) && (p.Contains(Permissions.All) || p.Contains(permission));

    public async Task<bool> ExistsAsync(string role, CancellationToken ct) => (await SnapshotAsync(ct)).ContainsKey(role);

    /// <summary>Permissions of every role; "*" expanded to the whole catalogue.</summary>
    public async Task<IReadOnlyDictionary<string, string[]>> ExpandedAsync(CancellationToken ct) =>
        (await SnapshotAsync(ct)).ToDictionary(x => x.Key, x => x.Value.Contains(Permissions.All) ? Permissions.Catalog : x.Value.Order().ToArray());

    public void Invalidate() => _loaded = DateTimeOffset.MinValue;

    private async Task<Dictionary<string, HashSet<string>>> SnapshotAsync(CancellationToken ct)
    {
        if (clock.UtcNow - _loaded < Ttl) return _grants;
        await _lock.WaitAsync(ct);
        try
        {
            if (clock.UtcNow - _loaded < Ttl) return _grants;
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
            var grants = (await db.ListRolesAsync(ct)).ToDictionary(r => r.Name, _ => new HashSet<string>());
            foreach (var p in await db.ListRolePermissionsAsync(ct))
                if (grants.TryGetValue(p.Role, out var set)) set.Add(p.Permission);
            (_grants, _loaded) = (grants, clock.UtcNow);
            return grants;
        }
        finally { _lock.Release(); }
    }
}
