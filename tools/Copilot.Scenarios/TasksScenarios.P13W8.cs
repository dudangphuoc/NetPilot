using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Harness.Testing;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Persistence;
using Copilot.Modules.Providers.Runtime;
using Copilot.Modules.Tasks.Ai;
using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Reports.Import;
using Copilot.Modules.Tasks.Reports.Layouts;
using Copilot.Modules.Tasks.Reports.Snapshots;
using Copilot.Modules.Tasks.Reports.Summary;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP13W8Scenarios
{
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";
    private const string Markdown = "# Weekly update\n\n## Decisions needed\n\n- Vendor sign-off\n- Budget\n\n## Delivered\n\nAll planned work shipped.";

    private static ProjectDetailRow? project;
    private static ProjectDetailRow? other;
    private static readonly List<Guid> Connections = [];
    private static readonly List<Guid> Copies = [];

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w8_import_every_format", () => Formats(f));
        yield return new("tasks_p13w8_docx_image_becomes_attachment", () => DocxImage(f));
        yield return new("tasks_p13w8_broken_ai_json_falls_back", () => Broken(f));
        yield return new("tasks_p13w8_script_block_dropped", () => Script(f));
        yield return new("tasks_p13w8_summary_with_unknown_number_rejected", () => Summary(f));
        yield return new("tasks_p13w8_report_language_vi_and_en", () => Language(f));
        yield return new("tasks_p13w8_portfolio_overview_only_my_projects", () => Portfolio(f));
        yield return new("tasks_p13w8_duplicate_copies_layout", () => Duplicate(f));
        yield return new("tasks_p13w8_bot_weekly_report_snapshot_and_pdf", () => Bot(f));
        yield return new("tasks_p13w8_cleanup", () => Cleanup(f));
    }

    private static async Task<string?> Formats(RunsFixture f)
    {
        var p = await SetupAsync(f);
        return await WithSandboxAsync(f, async http =>
        {
            var files = new List<(string Name, byte[] Content)>
            {
                ("weekly.docx", await ReportAsync(http, "docx", false)), ("weekly.pdf", await ReportAsync(http, "pdf", false)),
                ("weekly.xlsx", await ReportAsync(http, "xlsx", false)), ("page.png", Convert.FromBase64String(Png)),
                ("weekly.html", Encoding.UTF8.GetBytes("<h1>Weekly</h1><p>Status of the week.</p><table><tr><th>Key</th><th>Title</th></tr><tr><td>A</td><td>B</td></tr></table>")),
                ("weekly.md", Encoding.UTF8.GetBytes(Markdown)),
            };
            var failures = new List<string>();
            foreach (var (name, content) in files)
            {
                f.Model.Current = new ScriptedChatClient();
                var result = await ImportAsync(f, p, name, content);
                var body = LayoutValidator.Parse(result.BodyJson);
                if (body.Blocks is not { Count: > 0 }) failures.Add($"{name}: no blocks ({string.Join(",", result.Warnings)})");
            }
            return Expect(failures.Count == 0, string.Join("; ", failures));
        });
    }

    private static Task<string?> DocxImage(RunsFixture f) => WithSandboxAsync(f, async http =>
    {
        var p = project ?? throw new InvalidOperationException("no project");
        f.Model.Current = new ScriptedChatClient();
        var result = await ImportAsync(f, p, "with-image.docx", await ReportAsync(http, "docx", true));
        var attachment = LayoutValidator.Parse(result.BodyJson).Blocks?.FirstOrDefault(b => b.Type == "attachment");
        var stored = attachment?.FileId is { } id ? await f.Get<FileStore>().GetAsync(f.Frank, id, CancellationToken.None) : null;
        return Expect(attachment is not null, $"no attachment block: {Cut(result.BodyJson)}")
            ?? Expect(stored is { Content.Length: > 0 } && stored.WorkspaceId == p.WorkspaceId, "the attachment file does not exist in the project workspace");
    });

    private static Task<string?> Broken(RunsFixture f) => WithSandboxAsync(f, async _ =>
    {
        var p = project ?? throw new InvalidOperationException("no project");
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("{\"schema\":1,\"blocks\":[{\"id\":\"x\",\"type\":"));
        var result = await ImportAsync(f, p, "weekly.md", Encoding.UTF8.GetBytes(Markdown));
        return Expect(result.Warnings.Contains(LayoutImporter.AiFallback), $"warnings: {string.Join(",", result.Warnings)}")
            ?? Expect(LayoutValidator.Parse(result.BodyJson).Blocks?.Any(b => b.Type == "heading") == true, "fallback lost the headings");
    });

    private static Task<string?> Script(RunsFixture f) => WithSandboxAsync(f, async _ =>
    {
        var p = project ?? throw new InvalidOperationException("no project");
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("""
            ```json
            {"schema":1,"blocks":[{"id":"h","type":"heading","text":"Weekly {{project.name}}","level":1},
              {"id":"s","type":"script","text":"alert(1)"},{"id":"d","type":"bullet_list","binding":{"source":"decisions"}}]}
            ```
            """));
        var result = await ImportAsync(f, p, "weekly.md", Encoding.UTF8.GetBytes(Markdown));
        var body = LayoutValidator.Parse(result.BodyJson);
        return Expect(!result.Warnings.Contains(LayoutImporter.AiFallback), $"the AI layout was not used: {string.Join(",", result.Warnings)}")
            ?? Expect(result.Warnings.Contains(LayoutImportReply.Dropped + "script"), $"warnings: {string.Join(",", result.Warnings)}")
            ?? Expect(body.Blocks?.Any(b => b.Type == "script") == false && body.Blocks?.Any(b => b.Binding?.Source == "decisions") == true,
                $"body: {Cut(result.BodyJson)}");
    });

    private static async Task<string?> Summary(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        const string body = """{"schema":1,"blocks":[{"id":"sum","type":"summary"}]}""";
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("We delivered 99 items this week."));
        var rejected = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, null, 7, false)).AsTask());
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("The team keeps a steady pace."));
        var accepted = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, null, 7, false)).AsTask());
        return Expect(rejected.Warnings.Contains(SummaryGuard.Rejected) && !rejected.Html.Contains("99 items", StringComparison.Ordinal),
                $"rejected: {string.Join(",", rejected.Warnings)} {Cut(rejected.Html)}")
            ?? Expect(accepted.Html.Contains("steady pace", StringComparison.Ordinal) && accepted.Warnings.Length == 0,
                $"accepted: {string.Join(",", accepted.Warnings)} {Cut(accepted.Html)}");
    }

    private static async Task<string?> Language(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        const string body = """
            {"schema":1,"language":"vi","blocks":[{"id":"sum","type":"summary"},{"id":"t","type":"table","binding":{"source":"changes"}},{"id":"s","type":"stat_line"}]}
            """;
        var vi = new ScriptedChatClient(ScriptedTurn.Say("Nhóm giữ nhịp ổn định."));
        f.Model.Current = vi;
        var stored = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, null, 7, false)).AsTask());
        var en = new ScriptedChatClient(ScriptedTurn.Say("The team keeps a steady pace."));
        f.Model.Current = en;
        var overridden = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, null, 7, false, "en")).AsTask());
        var failing = new ScriptedChatClient { FailNext = new InvalidOperationException("fake model down") };
        f.Model.Current = failing;
        var fallback = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, null, 7, false)).AsTask());
        f.Model.Current = new ScriptedChatClient();
        var bad = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, null, 7, false, "fr")).AsTask()));
        static string Prompt(ScriptedChatClient c) => c.Requests.FirstOrDefault().Messages?.FirstOrDefault()?.Text ?? "";
        return Expect(stored.Html.Contains("lang=\"vi\"", StringComparison.Ordinal) && stored.Html.Contains("<th>Mã</th>", StringComparison.Ordinal)
                && stored.Html.Contains("Đúng tiến độ", StringComparison.Ordinal) && stored.Html.Contains("Nhóm giữ nhịp", StringComparison.Ordinal)
                && Prompt(vi).EndsWith("Write the summary in Vietnamese.", StringComparison.Ordinal),
                $"vi: {string.Join(",", stored.Warnings)} {Prompt(vi)} {Cut(stored.Html)}")
            ?? Expect(overridden.Html.Contains("lang=\"en\"", StringComparison.Ordinal) && overridden.Html.Contains("<th>Key</th>", StringComparison.Ordinal)
                && overridden.Html.Contains("On track", StringComparison.Ordinal) && Prompt(en).EndsWith("Write the summary in English.", StringComparison.Ordinal),
                $"en: {Prompt(en)} {Cut(overridden.Html)}")
            ?? Expect(fallback.Warnings.Contains(LlmSummaryWriter.Failed) && fallback.Html.Contains("đúng tiến độ", StringComparison.Ordinal),
                $"fallback: {string.Join(",", fallback.Warnings)} {Cut(fallback.Html)}")
            ?? Expect(bad is not null, "language fr was accepted");
    }

    private static async Task<string?> Portfolio(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        other = await f.As(f.Erin, m => m.Send(new CreateTaskProjectCommand(Key(), "Dự án của Erin", "", "kanban")).AsTask());
        const string body = """{"schema":1,"blocks":[{"id":"t","type":"table","binding":{"source":"portfolio_overview"},"columns":[{"header":"Key","field":"key"},{"header":"Health","field":"health"},{"header":"Late","field":"late"}]}]}""";
        var mine = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(null, body, null, 7, false)).AsTask());
        var scoped = await f.As(f.Frank, m => m.Query(new RenderReportLayoutQuery(p.Id, body, null, 7, false)).AsTask());
        return Expect(mine.Html.Contains($"<td>{p.Key}</td><td>Late</td><td>1</td>", StringComparison.Ordinal), $"overview: {Cut(mine.Html)}")
            ?? Expect(!mine.Html.Contains(other.Key, StringComparison.Ordinal), "another user's project is in the overview")
            ?? Expect(mine.Warnings.Length == 0, $"warnings: {string.Join(",", mine.Warnings)}")
            ?? Expect(scoped.Warnings.Contains(LayoutDataSet.PortfolioOnly), $"project warnings: {string.Join(",", scoped.Warnings)}");
    }

    private static async Task<string?> Duplicate(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var saved = await f.As(f.Frank, m => m.Send(new SaveReportLayoutCommand(p.Id, null, "Weekly for copy", SimpleLayout, false)).AsTask());
        var copy = await f.As(f.Frank, m => m.Send(new DuplicateTaskProjectCommand(p.Id, Key(), "Bản sao báo cáo", false, false, false)).AsTask());
        Copies.Add(copy.Id);
        var layouts = await f.As(f.Frank, m => m.Query(new ListReportLayoutsQuery(copy.Id, false)).AsTask());
        var copied = layouts.FirstOrDefault(l => l.Name == saved.Name);
        return Expect(copied is not null && copied.LayoutKey != saved.LayoutKey && copied.ProjectId == copy.Id && copied.Body == saved.Body,
            $"layouts of the copy: {string.Join(",", layouts.Select(l => $"{l.Name}:{l.LayoutKey}"))}");
    }

    private static async Task<string?> Bot(RunsFixture f)
    {
        var p = project ?? throw new InvalidOperationException("no project");
        var layout = await f.As(f.Frank, m => m.Send(new SaveReportLayoutCommand(p.Id, null, "Weekly BOT", SimpleLayout, false)).AsTask());
        var before = (await f.As(f.Frank, m => m.Query(new ListReportSnapshotsQuery(p.Id)).AsTask())).Count;
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("The weekly report is ready."));
        var started = await f.As(f.Frank, m => m.Send(new RunProjectBotCommand(p.Id, BotKinds.WeeklyReport)).AsTask());
        var queued = (await RunsAsync(f, p)).FirstOrDefault(r => r.Id == started.Id);
        if (queued?.RunId is { } runId) await f.WaitAsync(runId);
        var done = (await RunsAsync(f, p)).FirstOrDefault(r => r.Id == started.Id);
        var snapshots = await f.As(f.Frank, m => m.Query(new ListReportSnapshotsQuery(p.Id)).AsTask());
        var pdfs = await CountAsync(f, "SELECT count(*) FROM files.files WHERE workspace_id = @id AND name LIKE '%-report-%.pdf' AND deleted_at IS NULL", p.WorkspaceId);
        return Expect(done is { Status: "completed" }, $"run {done?.Status} error {done?.Error}")
            ?? Expect(snapshots.Count == before + 1 && snapshots.Any(s => s.LayoutKey == layout.LayoutKey), $"snapshots {before} -> {snapshots.Count}")
            ?? Expect(pdfs >= 1, $"pdf files: {pdfs}");
    }

    private static async Task<string?> Cleanup(RunsFixture f)
    {
        foreach (var id in Copies) await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(id)).AsTask());
        if (project is { } p) await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
        if (other is { } o) await f.As(f.Erin, m => m.Send(new DeleteTaskProjectCommand(o.Id)).AsTask());
        foreach (var c in Connections) await f.As(f.Gina, m => m.Send(new DeleteConnectionCommand(c)).AsTask(), instanceAdmin: true);
        (project, other) = (null, null);
        Copies.Clear();
        Connections.Clear();
        f.Model.Current = new ScriptedChatClient();
        return null;
    }

    private const string SimpleLayout =
        """{"schema":1,"page":{"page_numbers":"page_x_of_y"},"blocks":[{"id":"h","type":"heading","text":"Weekly {{project.name}}","level":1},{"id":"t","type":"table","binding":{"source":"items"}}]}""";

    private static async Task<ProjectDetailRow> SetupAsync(RunsFixture f)
    {
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(Key(), "Báo cáo nhập", "", "weekly_delivery")).AsTask());
        project = p;
        var connection = await f.As(f.Gina, m => m.Send(new CreateConnectionCommand(OwnerKind.Instance, null, "Import " + Key(), ProviderProtocol.Chat,
            ProviderType.OpenAiCompatible, "https://openai.test/v1", "sk-import-w8", "m")).AsTask(), instanceAdmin: true);
        Connections.Add(connection);
        await f.As(f.Frank, m => m.Send(new SetProjectAiCommand(p.Id, connection, "m")).AsTask());
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, "Late work", "", p.Id, null, null, null, null, null, null, null, [])).AsTask());
        var health = (await f.As(f.Frank, m => m.Query(new Copilot.Modules.Tasks.Fields.ListProjectFieldsQuery(p.Id)).AsTask()))
            .Single(x => string.Equals(x.Field.Name, "Health", StringComparison.OrdinalIgnoreCase));
        await f.As(f.Frank, m => m.Send(new Copilot.Modules.Tasks.Fields.SetItemFieldValueCommand(p.Id, item.Id, health.Field.Id,
            new Copilot.Modules.Tasks.Fields.FieldValueInput(null, null, null, health.Options.Single(o => o.Name == "Late").Id))).AsTask());
        return p;
    }

    private static async Task<LayoutImportResult> ImportAsync(RunsFixture f, ProjectDetailRow p, string name, byte[] content)
    {
        var file = await f.Get<FileStore>().SaveAsync(f.Frank, p.WorkspaceId, name, "", content, "upload", CancellationToken.None);
        return await f.As(f.Frank, m => m.Send(new ImportReportLayoutCommand(p.Id, file.Id)).AsTask());
    }

    private static async Task<string?> WithSandboxAsync(RunsFixture f, Func<HttpClient, Task<string?>> body)
    {
        if (Environment.GetEnvironmentVariable("COPILOT_SANDBOX_URL") is not { Length: > 0 } url) return "COPILOT_SANDBOX_URL is not set; the real sandbox is needed";
        using var http = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromMinutes(2) };
        var previous = f.Sandbox.Handler;
        f.Sandbox.Handler = request => Forward(http, request);
        try
        {
            return await body(http);
        }
        finally
        {
            f.Sandbox.Handler = previous;
        }
    }

    private static FakeResponse Forward(HttpClient http, HttpListenerRequest request)
    {
        using var reader = new StreamReader(request.InputStream, Encoding.UTF8);
        using var content = new StringContent(reader.ReadToEnd(), Encoding.UTF8, "application/json");
        using var response = http.PostAsync((request.RawUrl ?? "/").TrimStart('/'), content).GetAwaiter().GetResult();
        return new FakeResponse((int)response.StatusCode, response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult(), "application/json");
    }

    private static async Task<byte[]> ReportAsync(HttpClient http, string format, bool image)
    {
        var body = new JsonObject
        {
            ["title"] = "Weekly update", ["markdown"] = Markdown, ["format"] = format,
            ["tables"] = new JsonArray(new JsonObject
            {
                ["name"] = "Commitments", ["columns"] = new JsonArray("Key", "Title", "Forecast"),
                ["rows"] = new JsonArray(new JsonArray("A-1", "Vendor API", "2026-12-20"), new JsonArray("A-2", "Billing", "2026-12-24")),
            }),
            ["images"] = image ? new JsonArray(new JsonObject { ["name"] = "chart.png", ["content"] = Png }) : new JsonArray(),
        };
        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await http.PostAsync("ops/report", content);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"sandbox report {format}: {(int)response.StatusCode} {Cut(text)}");
        return Convert.FromBase64String(JsonNode.Parse(text)?["files"]?[0]?["content"]?.GetValue<string>() ?? "");
    }

    private static Task<List<BotRunView>> RunsAsync(RunsFixture f, ProjectDetailRow p) =>
        f.As(f.Frank, m => m.Query(new ListProjectBotRunsQuery(p.Id)).AsTask());

    private static async Task<long> CountAsync(RunsFixture f, string sql, object id)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync() ?? 0L, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Key() => "W" + new string([.. Guid.CreateVersion7().ToString("N")[^7..].Select(c => (char)('A' + c % 26))]);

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
