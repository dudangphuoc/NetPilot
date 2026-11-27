using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Email;

/// <summary>"Forgot password": mails a one-time reset link (C-46). The answer is the same whether or not the address
/// has an account, so it cannot be used to probe emails.</summary>
[Access(AccessKind.Anonymous)]
public sealed record RequestPasswordResetCommand(string Email) : ICommand<bool>;

/// <summary>Handles <see cref="RequestPasswordResetCommand"/>.</summary>
public sealed class RequestPasswordResetCommandHandler(IWriteSession db, IClock clock, TokenService tokens, MailOptions mail)
    : ICommandHandler<RequestPasswordResetCommand, bool>
{
    public async ValueTask<bool> Handle(RequestPasswordResetCommand c, CancellationToken ct)
    {
        if (!mail.Enabled) throw new ForbiddenException("IAM_MAIL_DISABLED", "Email is not set up on this instance");
        IdentityRules.Require(("email", IdentityRules.IsEmail(c.Email), "Invalid email"));
        var user = await db.GetMailUserAsync(c.Email.Trim(), ct);
        if (user is null || await EmailTokens.IssuedRecentlyAsync(db, clock, user.Id, EmailTokens.Reset, ct)) return true;
        var token = await EmailTokens.IssueAsync(db, tokens, clock, user.Id, EmailTokens.Reset, ct);
        await MailOutbox.EnqueueAsync(db, clock, "reset", MailTemplates.Reset(mail, user.Email, user.Name, token), ct);
        return true;
    }
}
