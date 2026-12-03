using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Exports;

public sealed class HtmlDocumentExporter(ICurrentUser user, ReportSandbox sandbox, FileStore files) : ITaskDocumentExporter
{
    public async ValueTask<TaskExportResult> ExportPdfAsync(TaskDocument document, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var pdf = await sandbox.RenderPdfAsync(document.Title, document.Html, document.Css, ct);
        var stored = await files.SaveAsync(userId, document.WorkspaceId, pdf.Name, "application/pdf", pdf.Content, "generated", ct);
        return new TaskExportResult(stored.Id, stored.Name, stored.MediaType);
    }
}
