namespace Copilot.Modules.Identity.Persistence;

public sealed record LoginUserRow(Guid Id, string? PasswordHash, int FailedLogins, DateTimeOffset? LockedUntil, bool EmailVerified);
