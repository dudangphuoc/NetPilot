using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Invites;

/// <summary>Looks up a usable invite code (trimmed, case-insensitive).</summary>
public static class Invite
{
    public static async Task<InviteInfoRow> RequireAsync(IReadSession db, string code, IClock clock, CancellationToken ct) =>
        await db.GetInviteAsync(code.Trim().ToUpperInvariant(), clock.UtcNow, ct)
        ?? throw new NotFoundException("IAM_INVITE_INVALID", "This invite code does not exist, has expired or has been used up");
}
