namespace Copilot.Modules.Identity.Persistence;

/// <summary>One of a user's active sign-in sessions (device list in the profile).</summary>
public sealed record UserSessionRow(Guid Id, string UserAgent, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt, DateTimeOffset ExpiresAt);
