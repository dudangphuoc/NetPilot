using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.Comments;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Views;

namespace Copilot.Modules.Tasks.Plugin;

public static class ProjectTaskViews
{
    public static JsonObject Projects(IEnumerable<ProjectListRow> rows) => new()
    {
        ["projects"] = new JsonArray([.. rows.Select(p => (JsonNode?)new JsonObject
        {
            ["id"] = p.Id.ToString(), ["key"] = p.Key, ["name"] = p.Name, ["role"] = p.Role, ["open_items"] = p.OpenItems, ["total_items"] = p.TotalItems,
            ["health"] = p.Health, ["closed"] = p.ClosedAt is not null,
        })]),
    };

    public static JsonObject Task(ItemRow r)
    {
        var item = TaskToolViews.Item(r, true);
        item["estimate_minutes"] = r.EstimateSeconds is { } s ? s / 60 : null;
        return item;
    }

    public static JsonObject Page(ProjectItemsPage page) => new()
    {
        ["items"] = new JsonArray([.. page.Groups.SelectMany(g => g.Items).Select(i => (JsonNode?)TaskToolViews.Item(i.Item, false))]),
        ["next_page"] = page.NextPage,
    };

    public static JsonObject Detail(ItemRow r, IEnumerable<TaskCommentView> comments, IEnumerable<TaskPullRequest> prs)
    {
        var item = Task(r);
        item["comments"] = new JsonArray([.. comments.Where(c => !c.Row.Deleted).Select(c => (JsonNode?)new JsonObject
        {
            ["id"] = c.Row.Id.ToString(), ["author"] = c.Row.AuthorName, ["at"] = c.Row.At.ToString("O"),
            ["body"] = UntrustedContent.Tag("task_comment", c.Row.Body),
        })]);
        item["pull_requests"] = new JsonArray([.. prs.Select(p => (JsonNode?)new JsonObject
        {
            ["repo"] = p.Repo, ["number"] = p.Number, ["title"] = UntrustedContent.Tag("pr_title", p.Title), ["url"] = p.Url, ["author"] = p.AuthorLogin,
            ["merged_at"] = p.MergedAt?.ToString("O"),
        })]);
        return item;
    }
}
