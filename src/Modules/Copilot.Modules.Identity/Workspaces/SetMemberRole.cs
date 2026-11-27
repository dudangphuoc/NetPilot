using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Add a user to a workspace or change their role (member.manage; owner role per MemberRules).</summary>
[RequiresPermission("member.manage")]
public sealed record SetMemberRoleCommand(Guid WorkspaceId, string Email, string Role) : ICommand<Guid>;

/// <summary>Handles <see cref="SetMemberRoleCommand"/>.</summary>
public sealed class SetMemberRoleCommandHandler(IWriteSession db, Copilot.Security.IClock clock, ICurrentUser user, RoleMatrix roles)
    : ICommandHandler<SetMemberRoleCommand, Guid>
{
    public async ValueTask<Guid> Handle(SetMemberRoleCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("role", await roles.ExistsAsync(c.Role, ct), "Unknown role"));
        var userId = await db.FindUserByEmailAsync(c.Email, ct) ?? throw new NotFoundException("IAM_USER_NOT_FOUND", "No user with this email");
        await MemberRules.RequireOwnerChangeAsync(db, user, c.WorkspaceId, await db.GetMemberRoleAsync(c.WorkspaceId, userId, ct), c.Role, ct);
        await db.UpsertMemberAsync(c.WorkspaceId, userId, c.Role, clock.UtcNow, ct);
        return userId;
    }
}
