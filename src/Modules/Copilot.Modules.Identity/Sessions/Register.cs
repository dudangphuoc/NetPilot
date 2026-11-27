using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Email;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Sessions;

/// <summary>Self sign-up (Identity:AllowSignup): an invite joins that workspace (C-42), else a personal workspace;
/// Chat only until an admin opens Admin Dashboard. With mail on, a verification link is mailed (C-46).</summary>
[Access(AccessKind.Anonymous)]
public sealed record RegisterCommand(string Email, string Name, string Password, string? InviteCode = null) : ICommand<RegisterResult>;

/// <summary>Handles <see cref="RegisterCommand"/>.</summary>
public sealed class RegisterCommandHandler(IWriteSession db, IClock clock, SignupPolicy policy, MailOptions mail, TokenService tokens)
    : ICommandHandler<RegisterCommand, RegisterResult>
{
    public async ValueTask<RegisterResult> Handle(RegisterCommand c, CancellationToken ct)
    {
        if (!policy.Enabled) throw new ForbiddenException("IAM_SIGNUP_DISABLED", "Self sign-up is turned off on this instance");
        IdentityRules.Require(("email", IdentityRules.IsEmail(c.Email), "Invalid email"), ("name", IdentityRules.IsName(c.Name), "1–80 characters"),
            ("password", SessionPolicy.IsStrong(c.Password), $"At least {SessionPolicy.MinPasswordLength} characters"));
        if (await db.FindUserByEmailAsync(c.Email, ct) is not null) throw new ConflictException("IAM_EMAIL_TAKEN", "A user with this email exists");
        var now = clock.UtcNow;
        var userId = Ids.New();
        await db.InsertUserAsync(userId, c.Email.Trim(), c.Name.Trim(), false, now, mail.Enabled ? null : now, ct);
        await db.SetPasswordAsync(userId, PasswordHasher.Hash(c.Password), ct);
        await db.SetUserAdminDashboardAsync(userId, false, ct);
        if (mail.Enabled) await VerificationMail.QueueAsync(db, tokens, clock, mail, userId, c.Email.Trim(), c.Name.Trim(), ct);
        if (c.InviteCode is { Length: > 0 } code)
        {
            var invite = await Invites.Invite.RequireAsync(db, code, clock, ct);
            await db.UpsertMemberAsync(invite.WorkspaceId, userId, invite.Role, now, ct);
            await db.UseInviteAsync(invite.Code, ct);
            return new RegisterResult(userId, invite.WorkspaceId, mail.VerificationRequired);
        }
        var workspaceId = Ids.New();
        await db.InsertWorkspaceAsync(workspaceId, await FreeSlugAsync(c.Email, ct), $"{c.Name.Trim()} (cá nhân)", now, ct);
        await db.UpsertMemberAsync(workspaceId, userId, Roles.Owner, now, ct);
        return new RegisterResult(userId, workspaceId, mail.VerificationRequired);
    }

    private async Task<string> FreeSlugAsync(string email, CancellationToken ct)
    {
        var local = new StringBuilder();
        foreach (var ch in email.Split('@')[0].ToLowerInvariant()) local.Append(char.IsAsciiLetterOrDigit(ch) ? ch : '-');
        var stem = local.ToString().Trim('-');
        if (stem.Length is 0 or > 40) stem = "user";
        for (var i = 0; i < 5; i++)
        {
            var slug = $"{stem}-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(2))}";
            if (!await db.WorkspaceSlugTakenAsync(slug, ct)) return slug;
        }
        throw new ConflictException("IAM_SLUG_TAKEN", "Could not pick a workspace slug, try again");
    }
}
