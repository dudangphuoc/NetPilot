namespace Copilot.Modules.Tasks.Access;

public sealed record ProjectAuditRow(Guid Id, Guid ProjectId, Guid? ActorId, Guid? TargetUserId, string? TargetEmail, string Action, string? Role,
    DateTimeOffset CreatedAt);
