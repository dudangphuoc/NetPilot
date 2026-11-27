using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Invites;

/// <summary>A signed-in user joins the invite's workspace (a user can belong to many); already a member → role
/// kept.</summary>
[Access(AccessKind.Authenticated)]
public sealed record AcceptInviteCommand(string Code) : ICommand<InviteInfoRow>;

/// <summary>Handles <see cref="AcceptInviteCommand"/>.</summary>
public sealed class AcceptInviteCommandHandler(IWriteSession db, IClock clock, ICurrentUser user) : ICommandHandler<AcceptInviteCommand, InviteInfoRow>
{
    public async ValueTask<InviteInfoRow> Handle(AcceptInviteCommand c, CancellationToken ct)
    {
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("IAM_KEY_SCOPED", "Sign in to accept an invite");
        var invite = await Invite.RequireAsync(db, c.Code, clock, ct);
        var me = user.RequireUser();
        if (await db.GetMemberRoleAsync(invite.WorkspaceId, me, ct) is null)
        {
            await db.UpsertMemberAsync(invite.WorkspaceId, me, invite.Role, clock.UtcNow, ct);
            await db.UseInviteAsync(invite.Code, ct);
        }
        return invite;
    }
}
