using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Items;

public static class ItemPatching
{
    public static ItemRow Apply(ItemRow row, TaskItemFields f) => row with
    {
        Key = f.Key ?? row.Key,
        ProjectId = f.ProjectId is { } project ? project.Value : row.ProjectId,
        Title = f.Title ?? row.Title,
        Description = f.Description ?? row.Description,
        Status = f.Status ?? row.Status,
        StatusCategory = f.StatusCategory ?? row.StatusCategory,
        AssigneePersonId = f.AssigneePersonId is { } assignee ? assignee.Value : row.AssigneePersonId,
        Priority = f.Priority is { } priority ? priority.Value : row.Priority,
        DueAt = f.DueAt is { } due ? due.Value : row.DueAt,
        EstimateSeconds = f.EstimateSeconds is { } estimate ? estimate.Value : row.EstimateSeconds,
        StoryPoints = f.StoryPoints is { } points ? points.Value : row.StoryPoints,
        Labels = f.Labels ?? row.Labels,
        DeletedRemoteAt = f.DeletedRemoteAt is { } deleted ? deleted.Value : row.DeletedRemoteAt,
        SprintId = f.SprintId is { } sprint ? sprint.Value : row.SprintId,
    };
}
