namespace Copilot.Modules.Identity.Persistence;

public sealed record InviteRow(string Code, Guid WorkspaceId, string Role, Guid CreatedBy, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, int? MaxUses,
    int Uses, DateTimeOffset? RevokedAt);
