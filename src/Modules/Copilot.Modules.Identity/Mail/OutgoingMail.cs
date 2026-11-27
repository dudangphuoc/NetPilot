namespace Copilot.Modules.Identity.Mail;

/// <summary>One mail to one address: plain text plus an HTML alternative.</summary>
public sealed record OutgoingMail(string To, string Subject, string Text, string Html);
