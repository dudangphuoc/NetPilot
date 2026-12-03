namespace Copilot.Modules.Tasks.Items;

public sealed record TaskItemFields
{
    public string? Key { get; init; }
    public TaskField<Guid?>? ProjectId { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? Status { get; init; }
    public string? StatusCategory { get; init; }
    public TaskField<Guid?>? AssigneePersonId { get; init; }
    public TaskField<string?>? Priority { get; init; }
    public TaskField<DateTimeOffset?>? DueAt { get; init; }
    public TaskField<int?>? EstimateSeconds { get; init; }
    public TaskField<decimal?>? StoryPoints { get; init; }
    public string[]? Labels { get; init; }
    public TaskField<DateTimeOffset?>? DeletedRemoteAt { get; init; }
    public TaskField<Guid?>? SprintId { get; init; }
}
