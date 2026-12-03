using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Modules.Tasks.Reports.Exports;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Templates;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.Reports.Plugin;

public static class TaskReportTools
{
    public const int MaxPreview = 100_000;

    public static readonly ToolPlugin Plugin = new("task-reports", "Template & PDF task",
        "Read and edit the sections of a task report template, preview them with task data and export tasks to PDF.",
        ["template_*", "tasks_export_pdf"], ["template", "mẫu", "section", "phần", "pdf", "xuất pdf", "báo cáo task", "report template"]);

    public static AIFunction SectionGet(ReportToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string templateId, CancellationToken ct, string sectionKey = "") => await runner.RunAsync(args, async (m, ws) =>
        {
            var sections = await m.Query(new ListTaskTemplateSectionsQuery(ws, ReportToolRunner.Id(templateId, "templateId")), ct);
            if (sectionKey.Trim() is { Length: > 0 } key)
                return sections.FirstOrDefault(s => s.SectionKey == key) is { } one ? Section(one, true) : new JsonObject { ["error"] = $"No section {key}" };
            return new JsonObject { ["sections"] = new JsonArray([.. sections.Select(s => (JsonNode?)Section(s, false))]) };
        }),
        new AIFunctionFactoryOptions
        {
            Name = "template_section_get", SerializerOptions = ReportsJson.Relaxed,
            Description = "List the sections of a task report template (key, kind, title, version), or read one section's HTML by sectionKey.",
        });

    public static AIFunction SectionUpdate(ReportToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string templateId, string sectionKey, string html, CancellationToken ct, string title = "", int expectedVersion = 0) =>
            await runner.RunAsync(args, async (m, ws) => Section(await m.Send(new UpdateTaskTemplateSectionCommand(ws, ReportToolRunner.Id(templateId, "templateId"),
                sectionKey.Trim(), title, html, expectedVersion > 0 ? expectedVersion : null), ct), true)),
        new AIFunctionFactoryOptions
        {
            Name = "template_section_update", SerializerOptions = ReportsJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Save a new version of one template section. html may use {{title}}, {{generated_at}}, {{count}}, {{#each tasks}}…{{/each}} "
                + "with key, title, status, assignee, priority, due_at, story_points, labels, estimate_hours. Pass expectedVersion to avoid overwriting.",
        });

    public static AIFunction Preview(ReportToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string templateId, CancellationToken ct, string sectionKey = "", string itemIds = "") =>
            await runner.RunAsync(args, async (m, ws) =>
            {
                var html = await m.Query(new PreviewTaskTemplateSectionQuery(ws, ReportToolRunner.Id(templateId, "templateId"), sectionKey,
                    ReportToolRunner.Ids(itemIds)), ct);
                return new JsonObject { ["html"] = html.Length > MaxPreview ? html[..MaxPreview] : html, ["truncated"] = html.Length > MaxPreview };
            }),
        new AIFunctionFactoryOptions
        {
            Name = "template_preview", SerializerOptions = ReportsJson.Relaxed,
            Description = "Render a template section (or the whole template when sectionKey is empty) as HTML with the given tasks (comma-separated item ids).",
        });

    public static AIFunction ExportPdf(ReportToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string templateId, string itemIds, CancellationToken ct) => await runner.RunAsync(args, async (m, ws) =>
        {
            var file = await m.Send(new ExportTaskPdfCommand(ws, ReportToolRunner.Id(templateId, "templateId"), ReportToolRunner.Ids(itemIds)), ct);
            return new JsonObject { ["file_id"] = file.FileId.ToString(), ["name"] = file.FileName, ["media_type"] = file.ContentType, ["url"] = $"/files/{file.FileId}" };
        }),
        new AIFunctionFactoryOptions
        {
            Name = "tasks_export_pdf", SerializerOptions = ReportsJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Export tasks (comma-separated item ids) to a PDF file using a report template; returns the file id and download url.",
        });

    private static Dictionary<string, object?> SideEffect => new() { [ToolMetadata.SideEffectKey] = true };

    private static JsonObject Section(SectionRow s, bool withHtml)
    {
        var node = new JsonObject { ["key"] = s.SectionKey, ["kind"] = s.Kind, ["title"] = s.Title, ["version"] = s.Version };
        if (withHtml) node["html"] = s.Html;
        return node;
    }
}
