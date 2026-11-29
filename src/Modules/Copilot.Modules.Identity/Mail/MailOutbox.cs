using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Mail;

public static class MailOutbox
{
    public static Task EnqueueAsync(IWriteSession db, IClock clock, string kind, OutgoingMail mail, CancellationToken ct) =>
        db.EnqueueMailAsync(Ids.New(), kind, mail.To, mail.Subject, mail.Text, mail.Html, clock.UtcNow, ct);
}
