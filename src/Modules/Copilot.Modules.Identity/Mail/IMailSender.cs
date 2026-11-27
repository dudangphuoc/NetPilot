namespace Copilot.Modules.Identity.Mail;

/// <summary>Delivers one mail now; throws when the server refuses it (the worker retries later).</summary>
public interface IMailSender
{
    Task SendAsync(OutgoingMail mail, CancellationToken ct);
}
