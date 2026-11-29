using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

public static class MemberRules
{
    public static async Task RequireOwnerChangeAsync(IReadSession db, ICurrentUser user, Guid workspaceId, string? currentRole, string? newRole,
        CancellationToken ct)
    {
        var touchesOwner = currentRole == Roles.Owner || newRole == Roles.Owner;
        if (!touchesOwner) return;
        if (!user.IsInstanceAdmin && !user.IsSystem && await db.GetMemberRoleAsync(workspaceId, user.RequireUser(), ct) != Roles.Owner)
            throw new ForbiddenException("IAM_OWNER_ONLY", "Only an owner can give, change or remove the owner role");
        if (currentRole == Roles.Owner && newRole != Roles.Owner && await db.CountOwnersAsync(workspaceId, ct) <= 1)
            throw new ConflictException("IAM_LAST_OWNER", "A workspace keeps at least one owner");
    }
}
