namespace Copilot.Modules.Tasks.Persistence;

public sealed record FieldRow(Guid Id, Guid WorkspaceId, Guid ProjectId, string Name, string Kind, int Position, string Settings, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
