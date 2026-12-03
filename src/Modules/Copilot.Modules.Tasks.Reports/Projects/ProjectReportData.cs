using System.Globalization;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Insights;
using Copilot.Modules.Tasks.People;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Modules.Tasks.Views;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Projects;

public sealed class ProjectReportData(IMediator mediator, ProjectInsights insights, IClock clock)
{
    public const int MaxItems = 1000;

    public async Task<ProjectReport> BuildAsync(ProjectDetailRow project, string kind, Guid? iterationId, Guid? viewId, string[] labels,
        CancellationToken ct)
    {
        var iteration = kind == ProjectReportKinds.Sprint ? await IterationAsync(project, iterationId, ct) : null;
        var items = await ItemsAsync(project, viewId, ct);
        var wanted = labels.Select(l => l.Trim()).Where(l => l.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        items = [.. items.Where(i => (iteration is null || i.Item.SprintId == iteration.Id) && (wanted.Count == 0 || i.Item.Labels.Any(wanted.Contains)))];
        var people = (await mediator.Query(new ListTaskPeopleQuery(project.WorkspaceId), ct)).ToDictionary(p => p.Id, p => p.DisplayName);
        var burnup = await insights.BurnupAsync(project, iteration?.StartsOn, iteration is null ? null : Min(iteration.EndsOn), ct);
        var breakdown = await insights.BreakdownAsync(project, InsightGroup.Status, ct);
        var data = Header(project, kind, iteration, [.. wanted]);
        var tasks = new JsonArray([.. items.Select(i => (JsonNode?)Item(i, people))]);
        data["items"] = tasks;
        data["tasks"] = tasks.DeepClone();
        data["count"] = items.Count;
        data["task"] = items.Count > 0 ? Item(items[0], people) : null;
        data["burnup_svg"] = BurnupSvg.Render(burnup);
        data["breakdown"] = new JsonArray([.. breakdown.Select(b => (JsonNode?)Group(b))]);
        return new ProjectReport(data, [.. items.Select(i => i.Item.Id)]);
    }

    private DateOnly Min(DateOnly day)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        return day < today ? day : today;
    }

    private async Task<InsightIterationRow> IterationAsync(ProjectDetailRow project, Guid? iterationId, CancellationToken ct)
    {
        var rows = await insights.IterationsAsync(project, iterationId, ct);
        if (iterationId is not null)
            return rows.FirstOrDefault() ?? throw new NotFoundException("TASKS_ITERATION_NOT_FOUND", "No such iteration in the project");
        if (rows.Count == 0) throw TemplateRules.Invalid("iteration_id", "The project has no iterations");
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        return rows.FirstOrDefault(r => r.StartsOn <= today && today <= r.EndsOn) ?? rows.LastOrDefault(r => r.StartsOn <= today) ?? rows[0];
    }

    private async Task<List<ProjectViewItem>> ItemsAsync(ProjectDetailRow project, Guid? viewId, CancellationToken ct)
    {
        var view = viewId ?? (await mediator.Query(new ListProjectViewsQuery(project.Id), ct)).Select(v => (Guid?)v.Row.Id).FirstOrDefault()
            ?? throw TemplateRules.Invalid("view_id", "The project has no views");
        var items = new List<ProjectViewItem>();
        int? page = 0;
        while (page is { } p && items.Count < MaxItems)
        {
            var result = await mediator.Query(new ListProjectItemsQuery(project.Id, view, p), ct);
            items.AddRange(result.Groups.SelectMany(g => g.Items));
            page = result.NextPage;
        }
        return [.. items.DistinctBy(i => i.Item.Id).Take(MaxItems)];
    }

    private JsonObject Header(ProjectDetailRow project, string kind, InsightIterationRow? iteration, string[] labels) => new()
    {
        ["kind"] = kind, ["title"] = HtmlText.Escape(project.Name),
        ["generated_at"] = clock.UtcNow.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture),
        ["project"] = new JsonObject
        {
            ["id"] = project.Id.ToString(), ["key"] = HtmlText.Escape(project.Key), ["name"] = HtmlText.Escape(project.Name),
            ["description"] = HtmlText.Escape(project.ShortDescription),
        },
        ["iteration"] = iteration is null ? null : Iteration(iteration),
        ["labels"] = HtmlText.Escape(string.Join(", ", labels)),
    };

    private static JsonObject Iteration(InsightIterationRow i) => new()
    {
        ["id"] = i.Id.ToString(), ["name"] = HtmlText.Escape(i.Name), ["starts_on"] = Day(i.StartsOn), ["ends_on"] = Day(i.EndsOn),
        ["state"] = HtmlText.Escape(i.State), ["total"] = i.Total, ["todo"] = i.Todo, ["in_progress"] = i.InProgress, ["done"] = i.Done,
    };

    private static JsonObject Item(ProjectViewItem i, IReadOnlyDictionary<Guid, string> people)
    {
        var json = ReportData.Task(i.Item, people);
        json["start"] = i.Start is { } s ? Day(s) : "";
        json["target"] = i.Target is { } t ? Day(t) : "";
        return json;
    }

    private static JsonObject Group(InsightBreakdownRow b) => new()
    {
        ["key"] = HtmlText.Escape(b.Key), ["label"] = HtmlText.Escape(b.Label), ["total"] = b.Total, ["todo"] = b.Todo,
        ["in_progress"] = b.InProgress, ["done"] = b.Done,
    };

    private static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
