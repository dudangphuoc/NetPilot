using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Exports;

public sealed class PdfTaskExporter(IWriteSession db, ICurrentUser user, TaskPolicies policies, ReportComposer composer, ReportSandbox sandbox, FileStore files,
    IEnumerable<ITaskTimelineSink> sinks, IClock clock, IAfterRollback afterRollback) : ITaskExporter
{
    public const string TimelineKind = "task.pdf_exported";

    public async ValueTask<TaskExportResult> ExportAsync(TaskExportRequest request, CancellationToken ct)
    {
        if (!string.Equals(request.Format, "pdf", StringComparison.OrdinalIgnoreCase)) throw TemplateRules.Invalid("format", "Only pdf is supported");
        var templateId = request.TemplateId ?? throw TemplateRules.Invalid("template_id", "A report template is required");
        await policies.RequireEnabledAsync(request.WorkspaceId, TaskFeatures.Reports, ct);
        var userId = user.RequireUser();
        var source = await composer.LoadAsync(db, request.WorkspaceId, templateId, request.ItemIds, ct);
        var (html, css) = composer.RenderDocument(source);
        var pdf = await sandbox.RenderPdfAsync(source.Template.Name, html, css, ct);
        var stored = await files.SaveAsync(userId, request.WorkspaceId, pdf.Name, "application/pdf", pdf.Content, "generated", ct);
        afterRollback.Enqueue($"tasks-pdf:{stored.Id}", _ => files.DeleteAsync(userId, stored.Id, CancellationToken.None));
        try
        {
            await RecordAsync(request, templateId, userId, source, stored, ct);
        }
        catch
        {
            await files.DeleteAsync(userId, stored.Id, CancellationToken.None);
            throw;
        }
        return new TaskExportResult(stored.Id, stored.Name, stored.MediaType);
    }

    private async Task RecordAsync(TaskExportRequest request, Guid templateId, Guid userId, ReportSource source, StoredFile stored, CancellationToken ct)
    {
        var exportId = Ids.New();
        var now = clock.UtcNow;
        var itemIds = TemplateRules.Items(request.ItemIds).ToArray();
        await db.InsertExportAsync(exportId, request.WorkspaceId, templateId, itemIds, "pdf", stored.Id, stored.Name, userId, now, ct);
        await AppendTimelineAsync(request.WorkspaceId, userId, exportId, source, stored, itemIds, now, ct);
    }

    private async Task AppendTimelineAsync(Guid workspaceId, Guid userId, Guid exportId, ReportSource source, StoredFile stored, Guid[] itemIds,
        DateTimeOffset now, CancellationToken ct)
    {
        var actor = await db.FindPersonByUserAsync(workspaceId, userId, ct);
        var reference = new JsonObject
        {
            ["export_id"] = exportId.ToString(), ["template_id"] = source.Template.Id.ToString(), ["file_id"] = stored.Id.ToString(),
            ["item_ids"] = new JsonArray([.. itemIds.Select(i => (JsonNode?)i.ToString())]),
        }.ToJsonString();
        var body = $"Exported PDF **{MarkdownText.Escape(stored.Name)}** from template **{MarkdownText.Escape(source.Template.Name)}** ({itemIds.Length} tasks)";
        Guid? itemId = itemIds.Length == 1 ? itemIds[0] : null;
        foreach (var sink in sinks) await sink.AppendAsync(db, workspaceId, null, itemId, TimelineKind, reference, body, actor, now, ct);
    }
}
