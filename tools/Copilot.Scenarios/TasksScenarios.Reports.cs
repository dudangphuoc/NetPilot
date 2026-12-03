using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Files.Commands;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Reports.Exports;
using Copilot.Modules.Tasks.Reports.Templates;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksReportsScenarios
{
    private const string DocxType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_reports_template_sections_versions_pdf", () => Flow(f));
    }

    private static async Task<string?> Flow(RunsFixture f)
    {
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask());
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Reports, false, "")).AsTask());
        var disabled = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListTaskTemplatesQuery(f.Workspace)).AsTask()));
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Reports, true, "")).AsTask());
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "task-template.docx"));
        var file = await f.As(f.Frank, m => m.Send(new UploadFileCommand(f.Workspace, "task-template.docx", DocxType, bytes)).AsTask());
        var template = await f.As(f.Frank, m => m.Send(new UploadTaskTemplateCommand(f.Workspace, null, file.Id)).AsTask());
        var sections = await f.As(f.Frank, m => m.Query(new ListTaskTemplateSectionsQuery(f.Workspace, template.Id)).AsTask());
        var block = sections.First(s => s.Kind == "block");
        var table = sections.FirstOrDefault(s => s.Kind == "table");
        var edited = await f.As(f.Frank, m => m.Send(new UpdateTaskTemplateSectionCommand(f.Workspace, template.Id, block.SectionKey, null,
            block.Html + "<p>Ghi chú: {{count}} task</p>", 1)).AsTask());
        var stale = await Throws<ConcurrencyConflictException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskTemplateSectionCommand(f.Workspace, template.Id,
            block.SectionKey, null, "<p>cũ</p>", 1)).AsTask()));
        var broken = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskTemplateSectionCommand(f.Workspace, template.Id,
            block.SectionKey, null, "{{#each tasks}}<p>", 2)).AsTask()));
        var rows = await CountAsync(f, "SELECT count(*) FROM tasks_reports.template_sections WHERE template_id = @id AND section_key = @key",
            ("id", template.Id), ("key", block.SectionKey));
        return Expect(disabled?.Reason == "TASKS_FEATURE_DISABLED", $"disabled reports: {disabled?.Reason ?? "allowed"}")
            ?? Expect(template.SectionCount >= 3 && sections.Count >= 3 && sections.Any(s => s.Kind == "header") && sections.Any(s => s.Kind == "footer")
                && table is not null && table.Html.Contains("{{#each tasks}}", StringComparison.Ordinal),
                $"sections: {string.Join(", ", sections.Select(s => $"{s.SectionKey}:{s.Kind}"))}")
            ?? Expect(edited.Version == 2 && edited.Html.Contains("Ghi chú", StringComparison.Ordinal) && rows == 2, $"edit: v{edited.Version}, rows {rows}")
            ?? Expect(stale is not null, "a stale section version was accepted")
            ?? Expect(broken is not null, "an unclosed {{#each}} was accepted")
            ?? await ExportAsync(f, template.Id, table!.SectionKey);
    }

    private static async Task<string?> ExportAsync(RunsFixture f, Guid templateId, string tableKey)
    {
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Báo cáo <b>PDF</b>", "", null, null, null, null, null, null, null, null,
            [])).AsTask());
        var preview = await f.As(f.Frank, m => m.Query(new PreviewTaskTemplateSectionQuery(f.Workspace, templateId, tableKey, [item.Id])).AsTask());
        var result = await f.As(f.Frank, m => m.Send(new ExportTaskPdfCommand(f.Workspace, templateId, [item.Id])).AsTask());
        var pdf = await f.As(f.Frank, m => m.Query(new GetFileQuery(result.FileId)).AsTask());
        var exports = await CountAsync(f, "SELECT count(*) FROM tasks_reports.exports WHERE template_id = @id", ("id", templateId));
        var unknown = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Send(new ExportTaskPdfCommand(f.Workspace, Guid.CreateVersion7(), [item.Id])).AsTask()));
        return Expect(preview.Contains(item.Key, StringComparison.Ordinal) && preview.Contains("Báo cáo &lt;b&gt;PDF&lt;/b&gt;", StringComparison.Ordinal)
                && !preview.Contains("{{", StringComparison.Ordinal), $"preview: {preview}")
            ?? Expect(result.ContentType == "application/pdf" && result.FileName.EndsWith(".pdf", StringComparison.Ordinal), $"export: {result.FileName} {result.ContentType}")
            ?? Expect(pdf.Content.AsSpan().StartsWith("%PDF"u8), $"file starts with {Encoding.ASCII.GetString(pdf.Content.AsSpan(0, Math.Min(8, pdf.Content.Length)))}")
            ?? Expect(exports == 1, $"exports recorded: {exports}")
            ?? Expect(unknown?.Reason == "TASKS_REPORTS_TEMPLATE_NOT_FOUND", $"unknown template: {unknown?.Reason ?? "exported"}");
    }

    public static FakeResponse FakeSandbox(HttpListenerRequest request)
    {
        using var reader = new StreamReader(request.InputStream, Encoding.UTF8);
        var body = JsonNode.Parse(reader.ReadToEnd());
        return request.RawUrl switch
        {
            "/ops/template_split" => Json(SplitReply),
            "/ops/pdf_render" when body?["html"]?.GetValue<string>() is { Length: > 0 } html => Json(new JsonObject
            {
                ["files"] = new JsonArray(new JsonObject
                {
                    ["name"] = "report.pdf", ["media_type"] = "application/pdf",
                    ["content"] = Convert.ToBase64String(Encoding.UTF8.GetBytes($"%PDF-1.7\n%fake {html.Length}\n")),
                }),
            }.ToJsonString()),
            _ => new FakeResponse(400, Encoding.UTF8.GetBytes("""{"detail":"unexpected"}"""), "application/json"),
        };
    }

    private const string SplitReply = """
        {"text":"6 sections","data":{"warnings":[],"sections":[
          {"key":"s1","kind":"header","title":"Header","html":"<p>Báo cáo task — {{title}}</p>"},
          {"key":"s2","kind":"block","title":"Tổng quan","html":"<h1>Tổng quan</h1><p>Báo cáo gồm {{count}} task của workspace.</p>"},
          {"key":"s3","kind":"block","title":"Danh sách task","html":"<h1>Danh sách task</h1>"},
          {"key":"s4","kind":"table","title":"Danh sách task (table)","html":"<table><tr><td><p>Mã</p></td><td><p>Tiêu đề</p></td></tr>{{#each tasks}}<tr><td>{{key}}</td><td>{{title}}</td></tr>{{/each}}</table>"},
          {"key":"s5","kind":"signature","title":"Ký duyệt","html":"<h1>Ký duyệt</h1><p>Người lập: ____</p>"},
          {"key":"s6","kind":"footer","title":"Footer","html":"<p>Copilot · xuất lúc {{generated_at}}</p>"}]},"files":[]}
        """;

    private static FakeResponse Json(string json) => new(200, Encoding.UTF8.GetBytes(json), "application/json");

    private static async Task<long> CountAsync(RunsFixture f, string sql, params (string Name, object Value)[] args)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        return (long)(await cmd.ExecuteScalarAsync() ?? 0L);
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
