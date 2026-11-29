namespace Copilot.Modules.Identity.Persistence;

public sealed record MailUserRow(Guid Id, string Email, string Name, bool EmailVerified);
