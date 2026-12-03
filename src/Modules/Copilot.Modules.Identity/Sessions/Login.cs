using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Sessions;

[Access(AccessKind.Anonymous)]
public sealed record LoginCommand(string Email, string Password, string UserAgent) : ICommand<LoginOutcome>;

public sealed class LoginCommandHandler(IWriteSession db, IClock clock, TokenService tokens, MailOptions mail) : ICommandHandler<LoginCommand, LoginOutcome>
{
    public async ValueTask<LoginOutcome> Handle(LoginCommand c, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var user = await db.GetLoginUserAsync(c.Email.Trim(), ct);
        if (user is null || user.PasswordHash is null)
        {
            PasswordHasher.Verify(c.Password, SessionPolicy.DummyHash);
            return LoginOutcome.Failed("IAM_INVALID_CREDENTIALS");
        }
        if (user.LockedUntil > now) return LoginOutcome.Failed("IAM_ACCOUNT_LOCKED");
        if (!PasswordHasher.Verify(c.Password, user.PasswordHash))
        {
            await db.RecordLoginFailureAsync(user.Id, SessionPolicy.MaxFailures, now + SessionPolicy.Lockout, ct);
            return LoginOutcome.Failed("IAM_INVALID_CREDENTIALS");
        }
        switch (await db.UserStatusGetAsync(user.Id, ct))
        {
            case UserStatuses.Pending: throw new ForbiddenException("IAM_PENDING_APPROVAL", "This account is waiting for an administrator to approve it");
            case UserStatuses.Offboarded: throw new ForbiddenException("IAM_ACCOUNT_OFFBOARDED", "This account has been offboarded");
        }
        if (mail.VerificationRequired && !user.EmailVerified) return LoginOutcome.Failed("IAM_EMAIL_UNVERIFIED");
        await db.ResetLoginFailuresAsync(user.Id, ct);
        var token = TokenService.New("cps_");
        var expires = now + SessionPolicy.Absolute;
        await db.InsertSessionAsync(Ids.New(), user.Id, tokens.Hash(token), Clip(c.UserAgent), now, expires, ct);
        return new LoginOutcome(true, token, expires, user.Id, null);
    }

    private static string Clip(string value) => value.Length <= 200 ? value : value[..200];
}
