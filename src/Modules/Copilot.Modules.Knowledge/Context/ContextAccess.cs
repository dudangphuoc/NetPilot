using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context;

public static class ContextAccess
{
    public static async Task<bool> CanReadAsync(ICurrentUser user, WorkspaceAuthorizer auth, string layer, Guid? workspaceId, Guid? ownerUserId, CancellationToken ct) =>
        layer switch
        {
            ContextLayers.Shared => user.UserId is not null || user.IsSystem,
            ContextLayers.Workspace => workspaceId is { } ws && await auth.HasAsync(ws, "workspace.read", ct),
            ContextLayers.Personal => ownerUserId is { } owner && owner == user.UserId && workspaceId is { } ws && await auth.HasAsync(ws, "workspace.read", ct),
            _ => false,
        };

    public static async Task<bool> CanWriteAsync(ICurrentUser user, WorkspaceAuthorizer auth, string layer, Guid? workspaceId, Guid? ownerUserId, CancellationToken ct) =>
        layer switch
        {
            ContextLayers.Shared => user.IsSystem || (user.IsInstanceAdmin && user.KeyWorkspaceId is null && user.UserId is not null),
            ContextLayers.Workspace => workspaceId is { } ws && await auth.HasAsync(ws, "knowledge.manage", ct),
            ContextLayers.Personal => await CanReadAsync(user, auth, layer, workspaceId, ownerUserId, ct),
            _ => false,
        };

    public static async Task<ContextPackRow> ReadableAsync(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, Guid packId, CancellationToken ct)
    {
        var pack = await db.ContextGetPackAsync(packId, ct) ?? throw ContextRules.NotFound();
        if (!await CanReadAsync(user, auth, pack.Layer, pack.WorkspaceId, pack.OwnerUserId, ct)) throw ContextRules.NotFound();
        return pack;
    }

    public static async Task<ContextPackRow> WritableAsync(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, Guid packId, CancellationToken ct)
    {
        var pack = await ReadableAsync(db, user, auth, packId, ct);
        if (!await CanWriteAsync(user, auth, pack.Layer, pack.WorkspaceId, pack.OwnerUserId, ct)) throw Denied(pack.Layer);
        return pack;
    }

    public static async Task RequireCreateAsync(ICurrentUser user, WorkspaceAuthorizer auth, string layer, Guid? workspaceId, Guid? ownerUserId, CancellationToken ct)
    {
        if (!await CanWriteAsync(user, auth, layer, workspaceId, ownerUserId, ct)) throw Denied(layer);
    }

    public static async Task RequireWorkspaceAsync(WorkspaceAuthorizer auth, Guid? workspaceId, CancellationToken ct)
    {
        if (workspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
    }

    private static ForbiddenException Denied(string layer) => new("IAM_PERMISSION_DENIED", layer switch
    {
        ContextLayers.Shared => "Shared context is edited by instance administrators signed in without a workspace-bound key",
        ContextLayers.Workspace => "Missing permission knowledge.manage in this workspace",
        _ => "Personal context is edited by its owner",
    });
}
