using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Email;

/// <summary>Mails the verification link again for an unverified account; same answer for any address.</summary>
[Access(AccessKind.Anonymous)]
public sealed record ResendVerificationCommand(string Email) : ICommand<bool>;

/// <summary>Handles <see cref="ResendVerificationCommand"/>.</summary>
public sealed class ResendVerificationCommandHandler(IWriteSession db, IClock clock, TokenService tokens, MailOptions mail)
    : ICommandHandler<ResendVerificationCommand, bool>
{
    public async ValueTask<bool> Handle(ResendVerificationCommand c, CancellationToken ct)
    {
        if (!mail.Enabled) throw new ForbiddenException("IAM_MAIL_DISABLED", "Email is not set up on this instance");
        IdentityRules.Require(("email", IdentityRules.IsEmail(c.Email), "Invalid email"));
        var user = await db.GetMailUserAsync(c.Email.Trim(), ct);
        if (user is null || user.EmailVerified || await EmailTokens.IssuedRecentlyAsync(db, clock, user.Id, EmailTokens.Verify, ct)) return true;
        await VerificationMail.QueueAsync(db, tokens, clock, mail, user.Id, user.Email, user.Name, ct);
        return true;
    }
}
