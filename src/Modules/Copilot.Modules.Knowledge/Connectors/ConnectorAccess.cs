using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Connectors;

public static class ConnectorAccess
{
    public static async Task RequireAsync(ICurrentUser user, WorkspaceAuthorizer auth, Guid workspaceId, string scope, Guid? ownerUserId, CancellationToken ct)
    {
        switch (scope)
        {
            case ConnectorScopes.Workspace:
                await auth.RequireAsync(workspaceId, "knowledge.manage", ct);
                return;
            case ConnectorScopes.Private:
                if (ownerUserId is null || ownerUserId != user.UserId) throw NotFound();
                await auth.RequireAsync(workspaceId, "workspace.read", ct);
                return;
            case ConnectorScopes.Instance:
                if (!user.IsInstanceAdmin && !user.IsSystem) throw NotFound();
                await auth.RequireAsync(workspaceId, "knowledge.manage", ct);
                return;
            default:
                throw new InvalidArgumentException("VALIDATION_FAILED", "scope: workspace | private | instance");
        }
    }

    public static async Task<ConnectorRow> LoadAsync(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, Guid workspaceId, Guid id, CancellationToken ct)
    {
        var row = await db.GetConnectorAsync(workspaceId, id, ct) ?? throw NotFound();
        await RequireAsync(user, auth, workspaceId, row.Scope, row.OwnerUserId, ct);
        RequireSharedEditor(user, row.Scope, row.Target);
        return row;
    }

    public static void RequireSharedEditor(ICurrentUser user, string scope, string target)
    {
        if (scope != ConnectorScopes.Instance || target != ConnectorTargets.Context || user.IsSystem || user.KeyWorkspaceId is null) return;
        throw new ForbiddenException("IAM_PERMISSION_DENIED", "A connector writing into a shared context pack needs a sign-in or an API key not bound to a workspace");
    }

    public static NotFoundException NotFound() => new("KNOWLEDGE_CONNECTOR_NOT_FOUND", "No such connector");
}
