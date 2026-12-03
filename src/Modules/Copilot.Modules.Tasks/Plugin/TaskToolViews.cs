using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Views;

namespace Copilot.Modules.Tasks.Plugin;

public static class TaskToolViews
{
    public static JsonObject Item(ItemRow r, bool full) => new()
    {
        ["id"] = r.Id.ToString(), ["key"] = r.Key, ["trust"] = UntrustedContent.Trust, ["title"] = UntrustedContent.Tag("task_title", r.Title), ["status"] = r.Status, ["status_category"] = r.StatusCategory,
        ["priority"] = r.Priority, ["labels"] = new JsonArray([.. r.Labels.Select(l => (JsonNode?)UntrustedContent.Tag("task_label", l))]), ["sprint_id"] = r.SprintId?.ToString(),
        ["assignee_person_id"] = r.AssigneePersonId?.ToString(), ["due_at"] = r.DueAt?.ToString("O"), ["version"] = r.Version,
        ["updated_at"] = r.UpdatedAt.ToString("O"), ["description"] = UntrustedContent.Tag("task_description", full ? r.Description : Short(r.Description, 300)),
    };

    public static JsonObject Items(IEnumerable<ItemRow> rows) => new() { ["items"] = new JsonArray([.. rows.Select(r => (JsonNode?)Item(r, false))]) };

    public static JsonObject Page(ProjectItemsPage page) => new()
    {
        ["view"] = page.View.Row.Name, ["next_page"] = page.NextPage,
        ["groups"] = new JsonArray([.. page.Groups.Select(g => (JsonNode?)new JsonObject
        {
            ["name"] = g.Name, ["items"] = new JsonArray([.. g.Items.Select(i => (JsonNode?)Item(i.Item, false))]),
        })]),
    };

    public static JsonObject Fields(IEnumerable<ProjectFieldView> fields) => new()
    {
        ["fields"] = new JsonArray([.. fields.Select(f => (JsonNode?)new JsonObject
        {
            ["id"] = f.Field.Id.ToString(), ["name"] = f.Field.Name, ["kind"] = f.Field.Kind,
            ["options"] = new JsonArray([.. f.Options.Select(o => (JsonNode?)new JsonObject
                { ["id"] = o.Id.ToString(), ["name"] = o.Name, ["category"] = o.Category })]),
        })]),
    };

    public static JsonObject Insights(List<InsightBreakdownRow> breakdown, List<InsightBurnupRow> burnup) => new()
    {
        ["breakdown"] = new JsonArray([.. breakdown.Select(b => (JsonNode?)new JsonObject
        {
            ["key"] = b.Key, ["label"] = b.Label, ["total"] = b.Total, ["todo"] = b.Todo, ["in_progress"] = b.InProgress, ["done"] = b.Done,
        })]),
        ["burnup"] = new JsonArray([.. burnup.TakeLast(30).Select(r => (JsonNode?)new JsonObject
            { ["day"] = r.Day.ToString("yyyy-MM-dd"), ["scope"] = r.Scope, ["done"] = r.Done })]),
    };

    private static string Short(string text, int max) => text.Length > max ? text[..max] + " […]" : text;
}
