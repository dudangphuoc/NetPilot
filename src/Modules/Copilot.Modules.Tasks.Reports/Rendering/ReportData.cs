using System.Globalization;
using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Reports.Rendering;

public static class ReportData
{
    public static JsonObject Build(string title, IReadOnlyList<ItemRow> items, IReadOnlyDictionary<Guid, string> people, DateTimeOffset now)
    {
        var tasks = new JsonArray([.. items.Select(i => (JsonNode?)Task(i, people))]);
        return new JsonObject
        {
            ["title"] = HtmlText.Escape(title), ["generated_at"] = now.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture),
            ["count"] = items.Count, ["tasks"] = tasks, ["task"] = items.Count > 0 ? Task(items[0], people) : null,
        };
    }

    private static JsonObject Task(ItemRow i, IReadOnlyDictionary<Guid, string> people) => new()
    {
        ["key"] = HtmlText.Escape(i.Key), ["title"] = HtmlText.Escape(i.Title), ["description"] = HtmlText.Escape(i.Description),
        ["status"] = HtmlText.Escape(i.Status), ["status_category"] = HtmlText.Escape(i.StatusCategory), ["priority"] = HtmlText.Escape(i.Priority),
        ["assignee"] = HtmlText.Escape(Person(i.AssigneePersonId, people)), ["reporter"] = HtmlText.Escape(Person(i.ReporterPersonId, people)),
        ["due_at"] = i.DueAt?.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
        ["story_points"] = i.StoryPoints?.ToString("0.##", CultureInfo.InvariantCulture) ?? "",
        ["estimate_hours"] = i.EstimateSeconds is { } s ? (s / 3600m).ToString("0.##", CultureInfo.InvariantCulture) : "",
        ["labels"] = HtmlText.Escape(string.Join(", ", i.Labels)),
        ["updated_at"] = i.UpdatedAt.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
    };

    private static string Person(Guid? id, IReadOnlyDictionary<Guid, string> people) =>
        id is { } p && people.TryGetValue(p, out var name) ? name : "";
}
