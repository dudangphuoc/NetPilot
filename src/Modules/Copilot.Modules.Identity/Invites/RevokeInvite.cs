using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Invites;

/// <summary>Stop an invite code from working (member.manage); people who joined stay.</summary>
[RequiresPermission("member.manage")]
public sealed record RevokeInviteCommand(Guid WorkspaceId, string Code) : ICommand<bool>;

/// <summary>Handles <see cref="RevokeInviteCommand"/>.</summary>
public sealed class RevokeInviteCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<RevokeInviteCommand, bool>
{
    public async ValueTask<bool> Handle(RevokeInviteCommand c, CancellationToken ct)
    {
        await db.RevokeInviteAsync(c.WorkspaceId, c.Code, clock.UtcNow, ct);
        return true;
    }
}
