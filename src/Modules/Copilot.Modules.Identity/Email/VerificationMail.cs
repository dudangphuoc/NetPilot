using Copilot.Data;
using Copilot.Modules.Identity.Mail;
using Copilot.Security;

namespace Copilot.Modules.Identity.Email;

/// <summary>Issues a verification link and queues the mail (sign-up and "send again").</summary>
public static class VerificationMail
{
    public static async Task QueueAsync(IWriteSession db, TokenService tokens, IClock clock, MailOptions mail, Guid userId, string email, string name, CancellationToken ct)
    {
        var token = await EmailTokens.IssueAsync(db, tokens, clock, userId, EmailTokens.Verify, ct);
        await MailOutbox.EnqueueAsync(db, clock, "verify", MailTemplates.Verify(mail, email, name, token), ct);
    }
}
