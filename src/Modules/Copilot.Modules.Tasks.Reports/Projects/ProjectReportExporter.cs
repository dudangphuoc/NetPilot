using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Projects;

public sealed class ProjectReportExporter(IWriteSession db, ICurrentUser user, ReportComposer composer, ReportSandbox sandbox, FileStore files, IClock clock,
    IAfterRollback afterRollback)
{
    public async Task<TaskExportResult> ExportAsync(ProjectDetailRow project, string kind, Guid templateId, ProjectReport report, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var source = await composer.LoadTemplateAsync(db, project.WorkspaceId, templateId, report.Data, ct);
        var (html, css) = composer.RenderDocument(source);
        var pdf = await sandbox.RenderPdfAsync(source.Template.Name, html, css, ct);
        var name = $"{project.Key.ToLowerInvariant()}-{kind}.pdf";
        var stored = await files.SaveAsync(userId, project.WorkspaceId, name, "application/pdf", pdf.Content, "generated", ct);
        afterRollback.Enqueue($"tasks-project-pdf:{stored.Id}", _ => files.DeleteAsync(userId, stored.Id, CancellationToken.None));
        try
        {
            await db.InsertExportAsync(Ids.New(), project.WorkspaceId, templateId, report.ItemIds, "pdf", stored.Id, stored.Name, userId, clock.UtcNow, ct);
        }
        catch
        {
            await files.DeleteAsync(userId, stored.Id, CancellationToken.None);
            throw;
        }
        return new TaskExportResult(stored.Id, stored.Name, stored.MediaType);
    }
}
