using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Access;

/// <summary>Checks that the caller's role in a workspace grants a permission; instance admins and the system
/// pass.</summary>
public sealed class WorkspaceAuthorizer(IReadSession db, ICurrentUser user, RoleMatrix matrix)
{
    public async Task RequireAsync(Guid workspaceId, string permission, CancellationToken ct)
    {
        if (!await HasAsync(workspaceId, permission, ct))
            throw new ForbiddenException("IAM_PERMISSION_DENIED", $"Missing permission {permission} in this workspace");
    }

    public async Task<bool> HasAsync(Guid workspaceId, string permission, CancellationToken ct)
    {
        if (user.IsSystem) return true;
        var userId = user.RequireUser();
        if (user.KeyWorkspaceId is { } keyWorkspace && keyWorkspace != workspaceId) return false;
        if (user.IsInstanceAdmin) return true;
        var role = await db.GetMemberRoleAsync(workspaceId, userId, ct);
        return role is not null && await matrix.GrantsAsync(role, permission, ct);
    }
}
