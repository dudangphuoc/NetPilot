namespace Copilot.Modules.Tasks.Persistence;

public sealed record ItemRow(Guid Id, Guid WorkspaceId, Guid? ProjectId, string Key, string Title, string Description, string Status, string StatusCategory,
    Guid? AssigneePersonId, Guid? ReporterPersonId, string? Priority, DateTimeOffset? DueAt, int? EstimateSeconds, decimal? StoryPoints, string[] Labels,
    DateTimeOffset? DeletedRemoteAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, int Version, Guid? SprintId = null);
