using Copilot.Cqrs;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Items;

public static class ItemRules
{
    public const string DefaultStatus = "To Do";

    private static readonly string[] Categories = ["todo", "in_progress", "done"];

    public static ItemRow Normalize(ItemRow row)
    {
        var (next, errors) = Clean(row);
        return errors.Count == 0 ? next : throw new ValidationException(errors);
    }

    public static ItemRow NormalizePatch(ItemRow current, TaskItemFields f)
    {
        var applied = ItemPatching.Apply(current, f);
        var (n, errors) = Clean(applied);
        var touched = Touched(f);
        foreach (var field in errors.Keys.Where(k => !touched.Contains(k)).ToArray()) errors.Remove(field);
        if (errors.Count > 0) throw new ValidationException(errors);
        return applied with
        {
            Key = f.Key is null ? current.Key : n.Key, Title = f.Title is null ? current.Title : n.Title,
            Status = f.Status is null ? current.Status : n.Status, Priority = f.Priority is null ? current.Priority : n.Priority,
            StoryPoints = f.StoryPoints is null ? current.StoryPoints : n.StoryPoints, Labels = f.Labels is null ? current.Labels : n.Labels,
        };
    }

    private static (ItemRow Row, Dictionary<string, string> Errors) Clean(ItemRow row)
    {
        var errors = new Dictionary<string, string>();
        var labels = row.Labels.Select(l => l.Trim()).Where(l => l.Length > 0).Distinct(StringComparer.Ordinal).ToArray();
        var priority = row.Priority?.Trim() is { Length: > 0 } p ? p : null;
        var next = row with
        {
            Key = row.Key.Trim(), Title = row.Title.Trim(), Status = row.Status.Trim(), Priority = priority, Labels = labels,
            StoryPoints = row.StoryPoints is { } sp ? decimal.Round(sp, 2) : null,
        };
        Check(errors, "key", next.Key.Length is >= 1 and <= 64, "1–64 characters");
        Check(errors, "title", next.Title.Length is >= 1 and <= 500, "1–500 characters");
        Check(errors, "description", next.Description.Length <= 100_000, "At most 100 000 characters");
        Check(errors, "status", next.Status.Length is >= 1 and <= 60, "1–60 characters");
        Check(errors, "status_category", Categories.Contains(next.StatusCategory), "One of todo, in_progress, done");
        Check(errors, "priority", priority is null || priority.Length <= 40, "At most 40 characters");
        Check(errors, "estimate_seconds", next.EstimateSeconds is null or >= 0, "Must not be negative");
        Check(errors, "story_points", next.StoryPoints is null || next.StoryPoints is >= 0 and < 1_000_000m, "0–999 999.99");
        Check(errors, "labels", labels.Length <= 50 && labels.All(l => l.Length <= 80), "At most 50 labels of 80 characters");
        return (next, errors);
    }

    private static HashSet<string> Touched(TaskItemFields f)
    {
        HashSet<string> touched = [with(StringComparer.Ordinal)];
        if (f.Key is not null) touched.Add("key");
        if (f.Title is not null) touched.Add("title");
        if (f.Description is not null) touched.Add("description");
        if (f.Status is not null) touched.Add("status");
        if (f.StatusCategory is not null) touched.Add("status_category");
        if (f.Priority is not null) touched.Add("priority");
        if (f.EstimateSeconds is not null) touched.Add("estimate_seconds");
        if (f.StoryPoints is not null) touched.Add("story_points");
        if (f.Labels is not null) touched.Add("labels");
        return touched;
    }

    private static void Check(Dictionary<string, string> errors, string field, bool ok, string message)
    {
        if (!ok) errors[field] = message;
    }
}
