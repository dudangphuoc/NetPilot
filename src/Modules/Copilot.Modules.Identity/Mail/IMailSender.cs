namespace Copilot.Modules.Identity.Mail;

public interface IMailSender
{
    Task SendAsync(OutgoingMail mail, CancellationToken ct);
}
