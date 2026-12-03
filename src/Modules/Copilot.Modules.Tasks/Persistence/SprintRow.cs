namespace Copilot.Modules.Tasks.Persistence;

public sealed record SprintRow(Guid Id, Guid WorkspaceId, Guid? ProjectId, string Name, DateOnly StartsOn, DateOnly EndsOn, string State, DateTimeOffset? ClosedAt,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, Guid? FieldId, int DurationDays);
