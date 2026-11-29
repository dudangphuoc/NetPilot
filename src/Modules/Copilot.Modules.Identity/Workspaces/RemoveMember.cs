using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

[RequiresPermission("member.manage")]
public sealed record RemoveMemberCommand(Guid WorkspaceId, Guid UserId) : ICommand<bool>;

public sealed class RemoveMemberCommandHandler(IWriteSession db, ICurrentUser user) : ICommandHandler<RemoveMemberCommand, bool>
{
    public async ValueTask<bool> Handle(RemoveMemberCommand c, CancellationToken ct)
    {
        var role = await db.GetMemberRoleAsync(c.WorkspaceId, c.UserId, ct) ?? throw new NotFoundException("IAM_MEMBER_NOT_FOUND", "Not a member");
        await MemberRules.RequireOwnerChangeAsync(db, user, c.WorkspaceId, role, null, ct);
        await db.RemoveMemberAsync(c.WorkspaceId, c.UserId, ct);
        return true;
    }
}
