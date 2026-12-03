namespace Copilot.Modules.Tasks.Access;

public sealed record ProjectJoinRequestRow(Guid Id, Guid ProjectId, string ProjectName, string ProjectKey, Guid UserId, string Role, string Message,
    DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, DateTimeOffset? DecidedAt, Guid? DecidedBy, string State);
