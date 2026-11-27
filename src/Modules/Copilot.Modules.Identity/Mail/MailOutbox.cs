using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Mail;

/// <summary>Queues a mail in the caller's transaction (iam.mail_outbox); MailWorker sends it after commit.</summary>
public static class MailOutbox
{
    public static Task EnqueueAsync(IWriteSession db, IClock clock, string kind, OutgoingMail mail, CancellationToken ct) =>
        db.EnqueueMailAsync(Ids.New(), kind, mail.To, mail.Subject, mail.Text, mail.Html, clock.UtcNow, ct);
}
