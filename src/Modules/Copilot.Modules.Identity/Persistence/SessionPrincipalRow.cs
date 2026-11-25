namespace Copilot.Modules.Identity.Persistence;

public sealed record SessionPrincipalRow(Guid SessionId, Guid UserId, bool IsInstanceAdmin, DateTimeOffset LastSeenAt);
