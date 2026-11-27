using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace Copilot.Modules.Identity.Mail;

/// <summary>SMTP submission with STARTTLS (System.Net.Mail: no implicit TLS, so use port 587, not 465).</summary>
public sealed class SmtpMailSender(MailOptions options) : IMailSender
{
    public async Task SendAsync(OutgoingMail mail, CancellationToken ct)
    {
        using var client = new SmtpClient(options.Host, options.Port) { EnableSsl = true, DeliveryMethod = SmtpDeliveryMethod.Network, Timeout = 30_000 };
        if (options.User.Length > 0) client.Credentials = new NetworkCredential(options.User, options.Password);
        using var message = new MailMessage { From = new MailAddress(options.Sender), Subject = mail.Subject, SubjectEncoding = Encoding.UTF8, Body = mail.Text,
            BodyEncoding = Encoding.UTF8, IsBodyHtml = false };
        message.To.Add(new MailAddress(mail.To));
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(mail.Html, Encoding.UTF8, MediaTypeNames.Text.Html));
        await client.SendMailAsync(message, ct);
    }
}
