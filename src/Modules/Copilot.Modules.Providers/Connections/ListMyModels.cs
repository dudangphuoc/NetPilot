using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;
using Copilot.Modules.Providers.Runtime;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Chat models the caller may pick for a turn in a workspace (own keys, workspace keys, instance keys as the
/// BYOK policy allows), one row per model, most specific owner first.</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListMyModelsQuery(Guid? WorkspaceId) : IQuery<List<ModelChoiceRow>>;

/// <summary>Handles <see cref="ListMyModelsQuery"/>.</summary>
public sealed class ListMyModelsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<ListMyModelsQuery, List<ModelChoiceRow>>
{
    public async ValueTask<List<ModelChoiceRow>> Handle(ListMyModelsQuery q, CancellationToken ct)
    {
        var userId = user.RequireUser();
        if (q.WorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        var policy = q.WorkspaceId is { } w ? await db.GetPolicyAsync(w, ct) ?? ConnectionResolver.Defaults : ConnectionResolver.Defaults;
        var scope = new Copilot.Harness.ProviderScope(q.WorkspaceId, userId);
        return [.. (await db.ListModelChoicesAsync(q.WorkspaceId, userId, ct))
            .Where(r => ConnectionResolver.Allowed(r.OwnerKind, scope, policy))
            .OrderBy(r => r.OwnerKind switch { OwnerKind.User => 0, OwnerKind.Workspace => 1, _ => 2 })
            .DistinctBy(r => r.Model).OrderBy(r => r.Model, StringComparer.OrdinalIgnoreCase)];
    }
}
