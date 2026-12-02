using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Knowledge.Commands;

public static class StoreAccess
{
    public static async Task RequireAsync(ICurrentUser user, WorkspaceAuthorizer auth, Guid? workspaceId, string permission, CancellationToken ct)
    {
        if (workspaceId is { } ws && ws != Guid.Empty)
        {
            await auth.RequireAsync(ws, permission, ct);
            return;
        }
        if (!user.IsSystem && !user.IsInstanceAdmin) throw new ForbiddenException("IAM_INSTANCE_ADMIN_ONLY", "Instance stores and quotas are managed by instance administrators");
    }

    public static Guid? Workspace(Guid? workspaceId) => workspaceId is { } ws && ws != Guid.Empty ? ws : null;
}
