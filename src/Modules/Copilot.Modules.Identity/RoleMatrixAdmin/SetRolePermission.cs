using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.RoleMatrixAdmin;

/// <summary>Grant or take back one permission of a role (instance admins); the owner role always keeps
/// everything.</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record SetRolePermissionCommand(string Role, string Permission, bool Granted) : ICommand<bool>;

/// <summary>Handles <see cref="SetRolePermissionCommand"/>.</summary>
public sealed class SetRolePermissionCommandHandler(IWriteSession db, RoleMatrix matrix, IAfterCommit after) : ICommandHandler<SetRolePermissionCommand, bool>
{
    public async ValueTask<bool> Handle(SetRolePermissionCommand c, CancellationToken ct)
    {
        if (c.Role == Roles.Owner) throw new ForbiddenException("IAM_OWNER_FIXED", "The owner role always has every permission");
        IdentityRules.Require(("permission", Permissions.Catalog.Contains(c.Permission), "Unknown permission"));
        if (!await matrix.ExistsAsync(c.Role, ct)) throw new NotFoundException("IAM_ROLE_NOT_FOUND", "No such role");
        if (c.Granted) await db.GrantRolePermissionAsync(c.Role, c.Permission, ct);
        else await db.RevokeRolePermissionAsync(c.Role, c.Permission, ct);
        after.Enqueue("iam.roles", _ => { matrix.Invalidate(); return Task.CompletedTask; });
        return true;
    }
}
