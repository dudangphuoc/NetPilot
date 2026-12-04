using System.Net;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Public;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP13W5Scenarios
{
    private const string Guess = "ABCDEFGHIJKLMNOP";
    private static ProjectDetailRow? project;
    private static Guid itemId;
    private static readonly Guid[] Snapshots = [Guid.CreateVersion7(), Guid.CreateVersion7()];
    private static readonly string[] Forbidden = ["@", "worklog", "user_id", "workspace_id", "jira", "token"];

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w5_unpublished_is_not_found", () => Unpublished(f));
        yield return new("tasks_p13w5_published_hides_private_data", () => Published(f));
        yield return new("tasks_p13w5_public_task_by_internal_link", () => Locate(f));
        yield return new("tasks_p13w5_comments_only_when_shown", () => Comments(f));
        yield return new("tasks_p13w5_reports_only_published_snapshots", () => Reports(f));
        yield return new("tasks_p13w5_unpublish_kills_link", () => Unpublish(f));
        yield return new("tasks_p13w5_rate_limit_429", () => RateLimit());
        yield return new("tasks_p13w5_cleanup", () => Cleanup(f));
    }

    private static async Task<string?> Unpublished(RunsFixture f)
    {
        if (Http() is null) return "COPILOT_PUBLIC_URL is not set; a running host on the scenario database is needed";
        var p = await SetupAsync(f);
        var state = await f.As(f.Frank, m => m.Query(new GetProjectPublishQuery(p.Id)).AsTask());
        var hidden = await StatusAsync($"/api/public/locate/{p.Id}/{itemId}");
        var guess = await StatusAsync($"/api/public/p/{Guess}");
        var items = await StatusAsync($"/api/public/p/{Guess}/items");
        return Expect(!state.Enabled && state.Slug.Length == 0, "a new project is published")
            ?? Expect(hidden == HttpStatusCode.NotFound, $"task of unpublished project located: {hidden}")
            ?? Expect(guess == HttpStatusCode.NotFound && items == HttpStatusCode.NotFound, $"guessed slug: {guess} {items}");
    }

    private static async Task<string?> Published(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var state = await f.As(f.Frank, m => m.Send(new SetProjectPublishCommand(p.Id, true, false)).AsTask());
        var root = $"/api/public/p/{state.Slug}";
        var bodies = new List<string>();
        foreach (var path in new[] { "", "/views", "/items", "/items/1", "/insights", "/reports" }) bodies.Add(await GetAsync(root + path));
        var all = string.Join("\n", bodies);
        var leaked = Forbidden.Where(w => all.Contains(w, StringComparison.OrdinalIgnoreCase)).ToList();
        return Expect(state.Enabled && state.Slug.Length == 16, $"publish state: {state.Enabled} {state.Slug}")
            ?? Expect(bodies[2].Contains("\"Size\"", StringComparison.Ordinal) && !all.Contains("Secret score", StringComparison.Ordinal),
                $"fields: {Cut(bodies[2])}")
            ?? Expect(leaked.Count == 0, $"leaked {string.Join(",", leaked)}: {Cut(all)}")
            ?? Expect(bodies[3].Contains("\"comments\":[]", StringComparison.Ordinal), $"comments while hidden: {Cut(bodies[3])}");
    }

    private static async Task<string?> Locate(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var slug = (await f.As(f.Frank, m => m.Query(new GetProjectPublishQuery(p.Id)).AsTask())).Slug;
        var at = await GetAsync($"/api/public/locate/{p.Id}/{itemId}");
        var task = await GetAsync($"/api/public/p/{slug}/items/1");
        var stranger = await StatusAsync($"/api/public/locate/{p.Id}/{Guid.CreateVersion7()}");
        var leaked = Forbidden.Where(w => task.Contains(w, StringComparison.OrdinalIgnoreCase)).ToList();
        return Expect(at.Contains($"\"slug\":\"{slug}\"", StringComparison.Ordinal) && at.Contains("\"number\":1", StringComparison.Ordinal), $"locate: {Cut(at)}")
            ?? Expect(task.Contains("Public item", StringComparison.Ordinal) && task.Contains("Visible body", StringComparison.Ordinal), $"task: {Cut(task)}")
            ?? Expect(!task.Contains("Secret score", StringComparison.Ordinal) && !task.Contains(itemId.ToString(), StringComparison.Ordinal), $"private field: {Cut(task)}")
            ?? Expect(leaked.Count == 0 && task.Contains("\"comments\":[]", StringComparison.Ordinal), $"leaked {string.Join(",", leaked)}: {Cut(task)}")
            ?? Expect(stranger == HttpStatusCode.NotFound, $"unknown item: {stranger}");
    }

    private static async Task<string?> Comments(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var before = await f.As(f.Frank, m => m.Query(new GetProjectPublishQuery(p.Id)).AsTask());
        var state = await f.As(f.Frank, m => m.Send(new SetProjectPublishCommand(p.Id, true, true)).AsTask());
        var item = await GetAsync($"/api/public/p/{state.Slug}/items/1");
        return Expect(state.Slug == before.Slug, "turning comments on changed the slug")
            ?? Expect(item.Contains("Public comment body", StringComparison.Ordinal), $"comment missing: {Cut(item)}");
    }

    private static async Task<string?> Reports(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var slug = (await f.As(f.Frank, m => m.Query(new GetProjectPublishQuery(p.Id)).AsTask())).Slug;
        var reports = await GetAsync($"/api/public/p/{slug}/reports");
        var hiddenPdf = await StatusAsync($"/api/public/p/{slug}/reports/{Snapshots[1]}/pdf");
        return Expect(reports.Contains(Snapshots[0].ToString(), StringComparison.Ordinal), $"published snapshot missing: {Cut(reports)}")
            ?? Expect(!reports.Contains(Snapshots[1].ToString(), StringComparison.Ordinal), "unpublished snapshot listed")
            ?? Expect(hiddenPdf == HttpStatusCode.NotFound, $"unpublished snapshot pdf: {hiddenPdf}");
    }

    private static async Task<string?> Unpublish(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var old = (await f.As(f.Frank, m => m.Query(new GetProjectPublishQuery(p.Id)).AsTask())).Slug;
        await f.As(f.Frank, m => m.Send(new SetProjectPublishCommand(p.Id, false, false)).AsTask());
        var off = await StatusAsync($"/api/public/p/{old}");
        var again = await f.As(f.Frank, m => m.Send(new SetProjectPublishCommand(p.Id, true, false)).AsTask());
        var oldAfter = await StatusAsync($"/api/public/p/{old}/items");
        var fresh = await StatusAsync($"/api/public/p/{again.Slug}");
        await f.As(f.Frank, m => m.Send(new SetProjectPublishCommand(p.Id, false, false)).AsTask());
        var audit = await f.As(f.Frank, m => m.Query(new Copilot.Modules.Tasks.Access.ListProjectAccessAuditQuery(p.Id, 50)).AsTask());
        return Expect(off == HttpStatusCode.NotFound, $"after unpublish: {off}")
            ?? Expect(again.Slug != old && oldAfter == HttpStatusCode.NotFound && fresh == HttpStatusCode.OK, $"republish: {oldAfter} {fresh}")
            ?? Expect(audit.Count(a => a.Row.Action == "published") == 2 && audit.Count(a => a.Row.Action == "unpublished") == 2,
                $"audit: {string.Join(",", audit.Select(a => a.Row.Action))}");
    }

    private static async Task<string?> RateLimit()
    {
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 61; i++) codes.Add(await StatusAsync($"/api/public/p/{Guess}"));
        return Expect(codes.Contains(HttpStatusCode.TooManyRequests), $"no 429 in {codes.Count} requests");
    }

    private static async Task<string?> Cleanup(RunsFixture f)
    {
        if (project is { } p) await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
        project = null;
        return null;
    }

    private static async Task<ProjectDetailRow> SetupAsync(RunsFixture f)
    {
        var key = "P" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, "Public project", "", "kanban")).AsTask());
        project = p;
        var size = (await f.As(f.Frank, m => m.Send(new CreateProjectFieldCommand(p.Id, "Size", "text")).AsTask())).Field.Id;
        var secret = (await f.As(f.Frank, m => m.Send(new CreateProjectFieldCommand(p.Id, "Secret score", "text")).AsTask())).Field.Id;
        var item = (await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, "Public item", "Visible body", p.Id, null, null, null, null, null, null,
            null, [])).AsTask())).Id;
        itemId = item;
        await f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item, size, new FieldValueInput("L", null, null, null))).AsTask());
        await f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item, secret, new FieldValueInput("42", null, null, null))).AsTask());
        await f.As(f.Frank, m => m.Send(new AddTaskCommentCommand(p.WorkspaceId, item, "Public comment body")).AsTask());
        await ExecAsync(f, p.Id, secret);
        return p;
    }

    private static async Task ExecAsync(RunsFixture f, Guid projectId, Guid hiddenField)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            UPDATE tasks.project_fields SET public_hidden = true WHERE id = @field;
            INSERT INTO tasks.report_snapshots (id, project_id, layout_key, period_start, period_end, data, published_at, created_at) VALUES
              (@s0, @project, 'weekly', current_date - 7, current_date, '{"items":{}}', now(), now()),
              (@s1, @project, 'weekly', current_date - 14, current_date - 7, '{"items":{}}', NULL, now());
            """, conn);
        cmd.Parameters.AddWithValue("field", hiddenField);
        cmd.Parameters.AddWithValue("project", projectId);
        cmd.Parameters.AddWithValue("s0", Snapshots[0]);
        cmd.Parameters.AddWithValue("s1", Snapshots[1]);
        await cmd.ExecuteNonQueryAsync();
    }

    private static HttpClient? client;

    private static HttpClient? Http() =>
        client ??= Environment.GetEnvironmentVariable("COPILOT_PUBLIC_URL") is { Length: > 0 } url ? new HttpClient { BaseAddress = new Uri(url) } : null;

    private static async Task<HttpStatusCode> StatusAsync(string path)
    {
        using var response = await (Http() ?? throw new InvalidOperationException("COPILOT_PUBLIC_URL is not set")).GetAsync(path);
        return response.StatusCode;
    }

    private static async Task<string> GetAsync(string path)
    {
        using var response = await (Http() ?? throw new InvalidOperationException("COPILOT_PUBLIC_URL is not set")).GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        return response.IsSuccessStatusCode ? text : throw new InvalidOperationException($"GET {path}: {(int)response.StatusCode} {Cut(text)}");
    }

    private static string Cut(string text) => text.Length > 600 ? text[..600] : text;

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
