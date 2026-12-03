namespace Copilot.Modules.Tasks.Items;

public sealed record TaskItemDraft(Guid WorkspaceId, string Title)
{
    public string? Key { get; init; }
    public Guid? ProjectId { get; init; }
    public string Description { get; init; } = "";
    public string Status { get; init; } = "To Do";
    public string StatusCategory { get; init; } = "todo";
    public Guid? AssigneePersonId { get; init; }
    public Guid? ReporterPersonId { get; init; }
    public string? Priority { get; init; }
    public DateTimeOffset? DueAt { get; init; }
    public int? EstimateSeconds { get; init; }
    public decimal? StoryPoints { get; init; }
    public string[] Labels { get; init; } = [];
    public Guid? ActorPersonId { get; init; }
    public DateTimeOffset? At { get; init; }
    public Guid? SprintId { get; init; }
}
