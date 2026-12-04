using System.Globalization;
using System.Text.Json.Nodes;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

public static class SprintReportJson
{
    public static JsonObject Write(SprintReport report) => new()
    {
        ["kind"] = "sprint",
        ["generated_at"] = report.GeneratedAt.ToString("O", CultureInfo.InvariantCulture),
        ["sprint"] = report.Sprint is { } s ? Sprint(s) : null,
        ["next_sprint"] = report.NextSprint,
        ["items"] = new JsonArray([.. report.Lines.Select(l => (JsonNode?)Line(l))]),
        ["risks"] = new JsonArray([.. report.Risks.Select(r => (JsonNode?)new JsonObject
        {
            ["code"] = r.Code, ["item_keys"] = new JsonArray([.. r.ItemKeys.Select(k => (JsonNode?)k)]),
        })]),
    };

    private static JsonObject Sprint(SprintReportSprintRow s) => new()
    {
        ["id"] = s.Id.ToString(), ["name"] = s.Name, ["starts_on"] = Day(s.StartsOn), ["ends_on"] = Day(s.EndsOn), ["state"] = s.State, ["goal"] = s.Goal,
    };

    private static JsonObject Line(SprintReportLine l) => new()
    {
        ["id"] = l.Item.Id.ToString(), ["key"] = l.Item.Key, ["title"] = l.Item.Title, ["status"] = l.Item.Status,
        ["status_category"] = l.Item.StatusCategory, ["assignee"] = l.Item.Assignee, ["labels"] = new JsonArray([.. l.Item.Labels.Select(x => (JsonNode?)x)]),
        ["story_points"] = l.Item.StoryPoints, ["estimate_seconds"] = l.Item.EstimateSeconds, ["progress"] = l.Progress, ["released"] = l.Released,
        ["reason"] = l.Reason, ["release_note"] = l.Item.ReleaseNote, ["release_version"] = l.Item.ReleaseVersion,
        ["release_at"] = l.Item.ReleaseAt?.ToString("O", CultureInfo.InvariantCulture),
    };

    public static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
