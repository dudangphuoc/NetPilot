namespace Copilot.Modules.Identity.Persistence;

/// <summary>An active user looked up by email for the mail flows.</summary>
public sealed record MailUserRow(Guid Id, string Email, string Name, bool EmailVerified);
