namespace Copilot.Modules.Identity.Persistence;

public sealed record UserSessionRow(Guid Id, string UserAgent, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt, DateTimeOffset ExpiresAt);
