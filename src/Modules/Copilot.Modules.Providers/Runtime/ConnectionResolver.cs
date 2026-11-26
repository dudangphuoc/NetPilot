using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>Keys a call may use, in order user → workspace → instance under the workspace BYOK policy (C-18);
/// read on every call so rotation and deletion apply at once.</summary>
public sealed class ConnectionResolver(IServiceScopeFactory scopes, SecretBox box)
{
    /// <summary>Allowed connections in order; InstanceAllowed tells whether the configured instance default may be
    /// used when there is none.</summary>
    public async Task<(IReadOnlyList<ResolvedConnection> Connections, bool InstanceAllowed)> ResolveAsync(ProviderScope scope, ProviderProtocol protocol, Guid? onlyConnection, CancellationToken ct)
    {
        await using var services = scopes.CreateAsyncScope();
        var db = services.ServiceProvider.GetRequiredService<IReadSession>();
        var policy = scope.WorkspaceId is { } ws ? await db.GetPolicyAsync(ws, ct) ?? Defaults : Defaults;
        var tier = protocol == ProviderProtocol.Decision ? "decision" : scope.Tier;
        var model = protocol == ProviderProtocol.Chat && scope.Model is { Length: > 0 } picked ? picked : null;
        var rows = await db.FindCandidatesAsync(protocol, tier, scope.WorkspaceId, scope.UserId, onlyConnection, model, ct);
        IReadOnlyList<ResolvedConnection> allowed = [.. rows.Where(r => Allowed(r.OwnerKind, scope, policy) || r.Id == onlyConnection).Select(Open)];
        return (allowed, Allowed(OwnerKind.Instance, scope, policy));
    }

    public static readonly PolicyRow Defaults = new(AllowUserKeys: true, AllowInstanceFallback: true);

    /// <summary>True when the workspace BYOK policy lets this scope use a key of that owner.</summary>
    public static bool Allowed(OwnerKind owner, ProviderScope scope, PolicyRow policy) => owner switch
    {
        OwnerKind.User => scope.WorkspaceId is null || policy.AllowUserKeys,
        OwnerKind.Workspace => true,
        _ => scope.WorkspaceId is null || policy.AllowInstanceFallback,
    };

    private ResolvedConnection Open(CandidateRow r) =>
        new(r.Id, r.OwnerKind, r.ProviderType, r.Endpoint, box.Open(r.Secret, r.KeyVersion, r.Id), r.Model, r.RotatedAt, r.MaxStateTokens, r.RpmLimit, r.InputPrice, r.OutputPrice);
}
