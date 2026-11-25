using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Add a user to a workspace or change their role.</summary>
[RequiresPermission("workspace.manage")]
public sealed record SetMemberRoleCommand(Guid WorkspaceId, string Email, string Role) : ICommand<Guid>;

/// <summary>Handles <see cref="SetMemberRoleCommand"/>.</summary>
public sealed class SetMemberRoleCommandHandler(IWriteSession db, Copilot.Security.IClock clock) : ICommandHandler<SetMemberRoleCommand, Guid>
{
    public async ValueTask<Guid> Handle(SetMemberRoleCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("role", Roles.All.Contains(c.Role), $"One of {string.Join(", ", Roles.All)}"));
        var userId = await db.FindUserByEmailAsync(c.Email, ct) ?? throw new NotFoundException("IAM_USER_NOT_FOUND", "No user with this email");
        await db.UpsertMemberAsync(c.WorkspaceId, userId, c.Role, clock.UtcNow, ct);
        return userId;
    }
}
