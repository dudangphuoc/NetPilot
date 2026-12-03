using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Email;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Sessions;

[Access(AccessKind.Anonymous)]
public sealed record RegisterCommand(string Email, string Name, string Password, string? InviteCode = null, string? ProjectInviteToken = null)
    : ICommand<RegisterResult>;

public sealed class RegisterCommandHandler(IWriteSession db, IClock clock, SignupPolicy policy, MailOptions mail, TokenService tokens,
    IEnumerable<IProjectInviteSignup> projectInvites) : ICommandHandler<RegisterCommand, RegisterResult>
{
    public async ValueTask<RegisterResult> Handle(RegisterCommand c, CancellationToken ct)
    {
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
        if (c.ProjectInviteToken is { Length: > 0 } token)
        {
            var redeemer = projectInvites.FirstOrDefault() ?? throw new NotFoundException("TASKS_INVITE_NOT_FOUND", "Project invites are not available");
            return new RegisterResult(userId, await redeemer.RedeemAsync(token, userId, c.Email.Trim(), ct), mail.VerificationRequired);
        }
        if (!policy.Enabled) throw new ForbiddenException("IAM_SIGNUP_DISABLED", "Self sign-up is turned off on this instance");
        await db.UserStatusSetAsync(userId, UserStatuses.Pending, now, null, ct);
        return new RegisterResult(userId, Guid.Empty, mail.VerificationRequired, true);
    }
}
