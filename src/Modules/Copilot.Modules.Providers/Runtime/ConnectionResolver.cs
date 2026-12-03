using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Providers.Runtime;

public sealed class ConnectionResolver(IServiceScopeFactory scopes, SecretBox box)
{
    public async Task<(IReadOnlyList<ResolvedConnection> Connections, bool InstanceAllowed)> ResolveAsync(ProviderScope scope, ProviderProtocol protocol, Guid? onlyConnection, CancellationToken ct)
    {
        if (scope.ConnectionId is { } pinned) return (await PinnedAsync(scope, protocol, pinned, ct), false);
        await using var services = scopes.CreateAsyncScope();
        var db = services.ServiceProvider.GetRequiredService<IReadSession>();
        var policy = scope.WorkspaceId is { } ws ? await db.GetPolicyAsync(ws, ct) ?? Defaults : Defaults;
        var tier = protocol == ProviderProtocol.Decision ? "decision" : scope.Tier;
        var model = protocol == ProviderProtocol.Chat && scope.Model is { Length: > 0 } picked ? picked : null;
        var rows = await db.FindCandidatesAsync(protocol, tier, scope.WorkspaceId, scope.UserId, onlyConnection, model, ct);
        IReadOnlyList<ResolvedConnection> allowed = [.. rows.Where(r => Allowed(r.OwnerKind, scope, policy) || r.Id == onlyConnection).Select(Open)];
        return (allowed, Allowed(OwnerKind.Instance, scope, policy));
    }

    private async Task<IReadOnlyList<ResolvedConnection>> PinnedAsync(ProviderScope scope, ProviderProtocol protocol, Guid pinned, CancellationToken ct)
    {
        if (scope.WorkspaceId is not { } ws) throw PinnedMismatch();
        await using var services = scopes.CreateAsyncScope();
        var db = services.ServiceProvider.GetRequiredService<IReadSession>();
        var tier = protocol == ProviderProtocol.Decision ? "decision" : scope.Tier;
        var model = protocol == ProviderProtocol.Chat && scope.Model is { Length: > 0 } picked ? picked : null;
        var rows = await db.FindCandidatesAsync(protocol, tier, ws, null, pinned, model, ct);
        IReadOnlyList<ResolvedConnection> own = [.. rows.Where(r => r.Id == pinned && r.OwnerKind is OwnerKind.Workspace or OwnerKind.Instance).Select(Open)];
        return own.Count > 0 ? own : throw PinnedMismatch();
    }

    private static ProviderException PinnedMismatch() =>
        new(ProviderCodes.NoEligibleModel, "The chosen connection does not belong to this workspace or does not offer the chosen model");

    public static readonly PolicyRow Defaults = new(AllowUserKeys: true, AllowInstanceFallback: true);

    public static bool Allowed(OwnerKind owner, ProviderScope scope, PolicyRow policy) => owner switch
    {
        OwnerKind.User => scope.WorkspaceId is null || policy.AllowUserKeys,
        OwnerKind.Workspace => true,
        _ => scope.WorkspaceId is null || policy.AllowInstanceFallback,
    };

    private ResolvedConnection Open(CandidateRow r) =>
        new(r.Id, r.OwnerKind, r.ProviderType, r.Endpoint, box.Open(r.Secret, r.KeyVersion, r.Id), r.Model, r.RotatedAt, r.MaxStateTokens, r.RpmLimit, r.InputPrice, r.OutputPrice);
}
