using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Items;

public static class ItemDiff
{
    public static List<TaskFieldChange> Compute(ItemRow? a, ItemRow b)
    {
        List<TaskFieldChange> changes = [];
        Add(changes, "key", a?.Key, b.Key, TasksJson.Of);
        Add(changes, "project_id", a?.ProjectId, b.ProjectId, TasksJson.Of);
        Add(changes, "title", a?.Title, b.Title, TasksJson.Of);
        Add(changes, "description", a?.Description, b.Description, TasksJson.Of);
        Add(changes, "status", a?.Status, b.Status, TasksJson.Of);
        Add(changes, "status_category", a?.StatusCategory, b.StatusCategory, TasksJson.Of);
        Add(changes, "assignee_person_id", a?.AssigneePersonId, b.AssigneePersonId, TasksJson.Of);
        Add(changes, "reporter_person_id", a?.ReporterPersonId, b.ReporterPersonId, TasksJson.Of);
        Add(changes, "priority", a?.Priority, b.Priority, TasksJson.Of);
        Add(changes, "due_at", a?.DueAt, b.DueAt, TasksJson.Of);
        Add(changes, "estimate_seconds", a?.EstimateSeconds, b.EstimateSeconds, TasksJson.Of);
        Add(changes, "story_points", a?.StoryPoints, b.StoryPoints, TasksJson.Of);
        Add(changes, "deleted_remote_at", a?.DeletedRemoteAt, b.DeletedRemoteAt, TasksJson.Of);
        Add(changes, "sprint_id", a?.SprintId, b.SprintId, TasksJson.Of);
        if (!(a?.Labels ?? []).SequenceEqual(b.Labels, StringComparer.Ordinal))
            changes.Add(new("labels", a is null ? null : TasksJson.Of(a.Labels), TasksJson.Of(b.Labels)));
        return changes;
    }

    private static void Add<T>(List<TaskFieldChange> changes, string field, T before, T after, Func<T, string?> json)
    {
        if (!EqualityComparer<T>.Default.Equals(before, after)) changes.Add(new(field, json(before), json(after)));
    }
}
