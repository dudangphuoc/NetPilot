using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Who may manage a connection (C-18): instance → instance admin; workspace → provider.write there; user →
/// only its owner (others get NOT_FOUND so personal keys are not revealed).</summary>
public sealed class ConnectionAccess(ICurrentUser user, WorkspaceAuthorizer auth, IReadSession db)
{
    public async Task RequireCreateAsync(OwnerKind owner, Guid? workspaceId, CancellationToken ct)
    {
        switch (owner)
        {
            case OwnerKind.Instance:
                if (!user.IsSystem && (!user.IsInstanceAdmin || user.KeyWorkspaceId is not null))
                    throw new ForbiddenException("PROVIDER_FORBIDDEN", "Only an instance admin manages instance connections");
                break;
            case OwnerKind.Workspace:
                await auth.RequireAsync(workspaceId ?? throw new InvalidArgumentException("PROVIDER_WORKSPACE_REQUIRED", "workspace_id is required"), "provider.write", ct);
                break;
            default:
                user.RequireUser();
                break;
        }
    }

    public async Task<ConnectionRow> RequireManageAsync(Guid id, CancellationToken ct)
    {
        var row = await db.GetConnectionAsync(id, ct) ?? throw NotFound();
        if (row.OwnerKind == OwnerKind.User)
            return user.IsSystem || row.UserId == user.UserId ? row : throw NotFound();
        await RequireCreateAsync(row.OwnerKind, row.WorkspaceId, ct);
        return row;
    }

    private static NotFoundException NotFound() => new("PROVIDER_CONNECTION_NOT_FOUND", "No such connection");
}
