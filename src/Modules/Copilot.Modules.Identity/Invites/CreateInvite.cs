using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Workspaces;
using Copilot.Security;

namespace Copilot.Modules.Identity.Invites;

/// <summary>Invite code with a role (member.manage; owner invites need an owner): sign-up or a signed-in user with it
/// joins this workspace. With Email the link is also mailed there (C-46).</summary>
[RequiresPermission("member.manage")]
public sealed record CreateInviteCommand(Guid WorkspaceId, string Role, int Days = 7, int? MaxUses = null, string? Email = null) : ICommand<string>;

/// <summary>Handles <see cref="CreateInviteCommand"/>.</summary>
public sealed class CreateInviteCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, RoleMatrix roles, MailOptions mail)
    : ICommandHandler<CreateInviteCommand, string>
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async ValueTask<string> Handle(CreateInviteCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("role", await roles.ExistsAsync(c.Role, ct), "Unknown role"), ("days", c.Days is >= 0 and <= 365, "0–365 (0 = never expires)"),
            ("max_uses", c.MaxUses is null or > 0, "Positive or empty"), ("email", c.Email is not { Length: > 0 } e || IdentityRules.IsEmail(e), "Invalid email"));
        if (c.Email is { Length: > 0 } && !mail.Enabled) throw new ForbiddenException("IAM_MAIL_DISABLED", "Email is not set up on this instance");
        await MemberRules.RequireOwnerChangeAsync(db, user, c.WorkspaceId, null, c.Role, ct);
        var code = string.Concat(RandomNumberGenerator.GetItems<char>(Alphabet, 10));
        var now = clock.UtcNow;
        await db.InsertInviteAsync(code, c.WorkspaceId, c.Role, user.RequireUser(), now, c.Days == 0 ? null : now.AddDays(c.Days), c.MaxUses, ct);
        if (c.Email is { Length: > 0 } to) await MailAsync(to.Trim(), code, ct);
        return code;
    }

    private async Task MailAsync(string to, string code, CancellationToken ct)
    {
        var invite = await db.GetInviteAsync(code, clock.UtcNow, ct) ?? throw new NotFoundException("IAM_INVITE_NOT_FOUND", "Invite not found");
        var inviter = await db.GetUserAsync(user.RequireUser(), ct);
        await MailOutbox.EnqueueAsync(db, clock, "invite", MailTemplates.Invite(mail, to, inviter?.Name ?? "Copilot", invite.WorkspaceName, invite.Role, code), ct);
    }
}
