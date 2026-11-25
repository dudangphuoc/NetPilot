namespace Copilot.Modules.Identity.Persistence;

public sealed record EmbedKeyRow(Guid Id, string Agent, string Name, string Hint, string[] AllowedOrigins, int RatePerMinute, DateTimeOffset CreatedAt, DateTimeOffset? RevokedAt);
