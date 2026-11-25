namespace Copilot.Modules.Identity.Persistence;

public sealed record ApiKeyRow(Guid Id, string Name, string Hint, Guid? WorkspaceId, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, DateTimeOffset? RevokedAt);
