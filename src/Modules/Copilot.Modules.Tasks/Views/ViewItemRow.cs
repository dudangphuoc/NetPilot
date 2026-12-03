using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Views;

public sealed record ViewItemRow(Guid Id, Guid WorkspaceId, Guid? ProjectId, string Key, string Title, string Description, string Status,
    string StatusCategory, Guid? AssigneePersonId, Guid? ReporterPersonId, string? Priority, DateTimeOffset? DueAt, int? EstimateSeconds,
    decimal? StoryPoints, string[] Labels, DateTimeOffset? DeletedRemoteAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, int Version, Guid? SprintId,
    string? GroupKey, string? GroupName, DateOnly? StartOn, DateOnly? TargetOn)
{
    public ItemRow ToItem() => new(Id, WorkspaceId, ProjectId, Key, Title, Description, Status, StatusCategory, AssigneePersonId, ReporterPersonId, Priority,
        DueAt, EstimateSeconds, StoryPoints, Labels, DeletedRemoteAt, CreatedAt, UpdatedAt, Version, SprintId);
}
