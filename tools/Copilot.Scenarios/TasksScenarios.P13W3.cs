using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Reports.Layouts;
using Copilot.Modules.Tasks.Reports.Snapshots;
using Copilot.Security;

namespace Copilot.Scenarios;

public static class TasksP13W3Scenarios
{
    private static ProjectDetailRow? project;
    private static readonly Dictionary<string, Guid> Fields = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Guid> HealthOptions = new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<Guid> Items = [];

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w3_preset_saved_twice_is_version_2", () => SavedTwice(f));
        yield return new("tasks_p13w3_render_blocks_without_script", () => Render(f));
        yield return new("tasks_p13w3_second_period_lists_changes", () => Periods(f));
        yield return new("tasks_p13w3_sandbox_pdf_pages_and_headings", () => Pdf(f));
        yield return new("tasks_p13w3_non_member_not_found", () => NonMember(f));
        yield return new("tasks_p13w3_cleanup", () => Cleanup(f));
    }

    private static async Task<string?> SavedTwice(RunsFixture f)
    {
        var p = await SetupAsync(f);
        var presets = await f.As(f.Frank, m => m.Query(new ListReportLayoutPresetsQuery()).AsTask());
        var weekly = presets.Single(x => x.Key == "weekly-update");
        var first = await f.As(f.Frank, m => m.Send(new SaveReportLayoutCommand(p.Id, null, "Weekly", weekly.BodyJson, false)).AsTask());
        var second = await f.As(f.Frank, m => m.Send(new SaveReportLayoutCommand(p.Id, first.LayoutKey, "Weekly v2", weekly.BodyJson, true)).AsTask());
        var listed = await f.As(f.Frank, m => m.Query(new ListReportLayoutsQuery(p.Id, false)).AsTask());
        var templates = await f.As(f.Frank, m => m.Query(new ListReportLayoutsQuery(null, true)).AsTask());
        var bad = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new SaveReportLayoutCommand(p.Id, null, "Bad",
            """{"schema":1,"blocks":[{"id":"x","type":"paragraph","text":"<b>raw</b>"}]}""", false)).AsTask()));
        return Expect(presets.Count == 3, $"presets: {presets.Count}")
            ?? Expect(first.Version == 1 && second.Version == 2 && second.LayoutKey == first.LayoutKey, $"versions {first.Version} {second.Version}")
            ?? Expect(listed is [{ Version: 2, Name: "Weekly v2" }], $"listed: {string.Join(",", listed.Select(l => $"{l.Name}:{l.Version}"))}")
            ?? Expect(templates.Any(t => t.LayoutKey == first.LayoutKey), "the template is not listed")
            ?? Expect(bad is not null, "raw HTML accepted");
    }

    private static async Task<string?> Render(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var body = await PresetAsync(f, "weekly-update");
        var plain = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, Today(f), 7, false)).AsTask());
        var preview = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, Today(f), 7, true)).AsTask());
        var unknown = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id,
            """{"schema":1,"blocks":[{"id":"u","type":"paragraph","text":"{{nope.value}}"},{"id":"t","type":"table","binding":{"source":"items"},"columns":[{"header":"Size","field":"Size"}]}]}""",
            Today(f), 7, false)).AsTask());
        return Expect(plain.Html.Contains("data-block-id=\"wu-h-decisions\"", StringComparison.Ordinal) && plain.Html.Contains("Decisions needed", StringComparison.Ordinal),
                "render lacks blocks or the Decisions needed heading")
            ?? Expect(!plain.Html.Contains("<script", StringComparison.OrdinalIgnoreCase), "script outside preview")
            ?? Expect(preview.Html.Contains("<script", StringComparison.Ordinal), "preview has no click script")
            ?? Expect(plain.Html.Contains("Need sign-off on vendor", StringComparison.Ordinal), "decision item missing")
            ?? Expect(plain.Warnings.Length == 0, $"warnings: {string.Join(",", plain.Warnings)}")
            ?? Expect(unknown.Warnings.Contains("LAYOUT_UNKNOWN_PLACEHOLDER") && unknown.Warnings.Contains("LAYOUT_MISSING_FIELD:Size"),
                $"warnings: {string.Join(",", unknown.Warnings)}");
    }

    private static async Task<string?> Periods(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var layout = (await f.As(f.Frank, m => m.Query(new ListReportLayoutsQuery(p.Id, false)).AsTask())).Single();
        var today = Today(f);
        var one = await f.As(f.Frank, m => m.Send(new ExportReportLayoutPdfCommand(p.Id, layout.LayoutKey, today.AddDays(-7), 7, true)).AsTask());
        await SetAsync(f, p, Items[0], "Health", new FieldValueInput(null, null, null, HealthOptions["Late"]));
        var changes = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id,
            """{"schema":1,"blocks":[{"id":"c","type":"table","binding":{"source":"changes"}}]}""", today, 7, false)).AsTask());
        var two = await f.As(f.Frank, m => m.Send(new ExportReportLayoutPdfCommand(p.Id, layout.LayoutKey, today, 7, true)).AsTask());
        var snapshots = await f.As(f.Frank, m => m.Query(new ListReportSnapshotsQuery(p.Id)).AsTask());
        var published = await f.As(f.Frank, m => m.Send(new SetReportSnapshotPublishedCommand(snapshots[0].Id, true)).AsTask());
        return Expect(one.ContentType == "application/pdf" && two.FileId != one.FileId, $"exports {one.FileName} {two.FileName}")
            ?? Expect(changes.Html.Contains("Health: On track -&gt; Late", StringComparison.Ordinal), $"changes: {Cut(changes.Html)}")
            ?? Expect(snapshots.Count == 2 && snapshots[0].PeriodEnd == today, $"snapshots: {snapshots.Count}")
            ?? Expect(published.PublishedAt is not null, "snapshot not published");
    }

    private static async Task<string?> Pdf(RunsFixture f)
    {
        if (Environment.GetEnvironmentVariable("COPILOT_SANDBOX_URL") is not { Length: > 0 } url) return "COPILOT_SANDBOX_URL is not set; the real sandbox is needed";
        var p = project ?? throw new InvalidOperationException("no project");
        using var http = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromMinutes(2) };
        var weekly = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, PresetSync("weekly-update"), Today(f), 7, false)).AsTask());
        var team = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, PresetSync("team-workflow"), Today(f), 7, false)).AsTask());
        var (weeklyText, _) = await ExtractAsync(http, weekly);
        var (_, teamPages) = await ExtractAsync(http, team);
        string[] headings = ["Decisions needed", "Problems, date changes and recovery", "Delivered this week", "Next commitments"];
        return Expect(weeklyText.Contains("Page 1 of", StringComparison.Ordinal), $"no page numbers: {Cut(weeklyText)}")
            ?? Expect(headings.All(h => weeklyText.Contains(h, StringComparison.Ordinal)), $"headings missing: {Cut(weeklyText)}")
            ?? Expect(teamPages >= 2, $"team-workflow pages: {teamPages}");
    }

    private static async Task<string?> NonMember(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var body = await PresetAsync(f, "performance");
        var render = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Query(new RenderReportLayoutQuery(p.Id, body, null, 7, false)).AsTask()));
        var list = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Query(new ListReportLayoutsQuery(p.Id, false)).AsTask()));
        var templates = await f.As(f.Erin, m => m.Query(new ListReportLayoutsQuery(null, true)).AsTask());
        return Expect(render?.Reason == "TASKS_PROJECT_NOT_FOUND" && list?.Reason == "TASKS_PROJECT_NOT_FOUND", $"non member: {render?.Reason} {list?.Reason}")
            ?? Expect(templates.All(t => t.ProjectId != p.Id), "a non member sees the project template");
    }

    private static async Task<string?> Cleanup(RunsFixture f)
    {
        if (project is { } p) await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
        project = null;
        Items.Clear();
        return null;
    }

    private static async Task<ProjectDetailRow> SetupAsync(RunsFixture f)
    {
        var key = "R" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, "Báo cáo tuần", "", "kanban")).AsTask());
        project = p;
        foreach (var (name, kind) in new[] { ("Health", "single_select"), ("Owner", "text"), ("Commitment", "date"), ("Forecast", "date"), ("Forecast reason", "text"),
            ("Decision", "text"), ("Recommendation", "text"), ("Decision due", "date"), ("Workstream", "text") })
            Fields[name] = (await f.As(f.Frank, m => m.Send(new CreateProjectFieldCommand(p.Id, name, kind)).AsTask())).Field.Id;
        var health = await f.As(f.Frank, m => m.Send(new SetFieldOptionsCommand(p.Id, Fields["Health"],
            [new(null, "On track", "green", null), new(null, "At risk", "yellow", null), new(null, "Late", "red", null), new(null, "Needs update", "gray", null)])).AsTask());
        foreach (var o in health.Options) HealthOptions[o.Name] = o.Id;
        await ItemsAsync(f, p);
        return p;
    }

    private static async Task ItemsAsync(RunsFixture f, ProjectDetailRow p)
    {
        var today = Today(f);
        Items.Clear();
        for (var i = 1; i <= 6; i++)
        {
            var n = i;
            Items.Add((await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, $"Report item {n}", "", p.Id, null, null, null, null, null, null, null, []))
                .AsTask())).Id);
        }
        await SetAsync(f, p, Items[0], "Health", new FieldValueInput(null, null, null, HealthOptions["On track"]));
        await SetAsync(f, p, Items[1], "Health", new FieldValueInput(null, null, null, HealthOptions["At risk"]));
        await SetAsync(f, p, Items[1], "Commitment", new FieldValueInput(null, null, today.AddDays(-2), null));
        await SetAsync(f, p, Items[1], "Forecast", new FieldValueInput(null, null, today.AddDays(5), null));
        await SetAsync(f, p, Items[1], "Forecast reason", new FieldValueInput("Waiting for the vendor API", null, null, null));
        await SetAsync(f, p, Items[2], "Decision", new FieldValueInput("Need sign-off on vendor", null, null, null));
        await SetAsync(f, p, Items[3], "Commitment", new FieldValueInput(null, null, today.AddDays(3), null));
        await SetAsync(f, p, Items[4], "Health", new FieldValueInput(null, null, null, HealthOptions["Late"]));
        await DoneAsync(f, p, Items[5]);
    }

    private static async Task DoneAsync(RunsFixture f, ProjectDetailRow p, Guid item)
    {
        var fields = await f.As(f.Frank, m => m.Query(new ListProjectFieldsQuery(p.Id)).AsTask());
        var status = fields.Single(x => x.Field.Kind == FieldKinds.Status);
        var done = status.Options.First(o => o.Category == "done").Id;
        await f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item, status.Field.Id, new FieldValueInput(null, null, null, done))).AsTask());
    }

    private static Task SetAsync(RunsFixture f, ProjectDetailRow p, Guid item, string field, FieldValueInput value) =>
        f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item, Fields[field], value)).AsTask());

    private static async Task<string> PresetAsync(RunsFixture f, string key) =>
        (await f.As(f.Frank, m => m.Query(new ListReportLayoutPresetsQuery()).AsTask())).Single(x => x.Key == key).BodyJson;

    private static string PresetSync(string key) => LayoutPresets.List().Single(x => x.Key == key).BodyJson;

    private static async Task<(string Text, int Pages)> ExtractAsync(HttpClient http, LayoutRendered rendered)
    {
        var pdf = await PostAsync(http, "ops/pdf_render", new JsonObject { ["title"] = "layout", ["html"] = rendered.Html, ["css"] = rendered.Css });
        var file = pdf?["files"]?[0]?["content"]?.GetValue<string>() ?? "";
        var result = await PostAsync(http, "ops/extract_text", new JsonObject { ["file"] = new JsonObject { ["name"] = "layout.pdf", ["content"] = file } });
        return (result?["text"]?.GetValue<string>() ?? "", result?["data"]?["pages"]?.GetValue<int>() ?? 0);
    }

    private static async Task<JsonNode?> PostAsync(HttpClient http, string op, JsonObject body)
    {
        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(op, content);
        var text = await response.Content.ReadAsStringAsync();
        return response.IsSuccessStatusCode ? JsonNode.Parse(text) : throw new InvalidOperationException($"sandbox {op}: {(int)response.StatusCode} {Cut(text)}");
    }

    private static DateOnly Today(RunsFixture f) => DateOnly.FromDateTime(f.Get<IClock>().UtcNow.UtcDateTime);

    private static string Cut(string text) => text.Length > 600 ? text[..600] : text;

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try
        {
            await body();
            return null;
        }
        catch (T e)
        {
            return e;
        }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
