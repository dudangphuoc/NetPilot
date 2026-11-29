namespace Copilot.Modules.Identity.Mail;

public sealed record OutgoingMail(string To, string Subject, string Text, string Html);
