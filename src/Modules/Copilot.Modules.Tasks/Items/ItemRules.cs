using Copilot.Cqrs;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Items;

public static class ItemRules
{
    private static readonly string[] Categories = ["todo", "in_progress", "done"];

    public static ItemRow Normalize(ItemRow row)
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
        return errors.Count == 0 ? next : throw new ValidationException(errors);
    }

    private static void Check(Dictionary<string, string> errors, string field, bool ok, string message)
    {
        if (!ok) errors[field] = message;
    }
}
