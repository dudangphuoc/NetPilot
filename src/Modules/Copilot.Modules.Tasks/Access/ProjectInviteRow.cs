namespace Copilot.Modules.Tasks.Access;

public sealed record ProjectInviteRow(Guid Id, Guid ProjectId, string ProjectName, string ProjectKey, string Name, string Email, string Role, Guid CreatedBy,
    DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, DateTimeOffset? AcceptedAt, Guid? AcceptedBy, DateTimeOffset? RevokedAt, string State);
