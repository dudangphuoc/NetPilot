using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Modules.Tasks.Reports.Snapshots;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Layouts;

[Access(AccessKind.Authenticated)]
public sealed record ExportReportLayoutPdfCommand(Guid? ProjectId, string LayoutKey, DateOnly? PeriodEnd, int PeriodDays, bool Snapshot, string? Language = null) : ICommand<LayoutExportResult>;

public sealed class ExportReportLayoutPdfCommandHandler(IWriteSession db, LayoutScope scope, LayoutComposer composer, ReportSandbox sandbox, FileStore files,
    IClock clock, IAfterRollback afterRollback) : ICommandHandler<ExportReportLayoutPdfCommand, LayoutExportResult>
{
    public async ValueTask<LayoutExportResult> Handle(ExportReportLayoutPdfCommand c, CancellationToken ct)
    {
        var owner = await scope.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var layout = await db.LayoutLatestAsync(c.LayoutKey, owner.ProjectId, owner.OwnerUserId, ct) ?? throw GetReportLayoutQueryHandler.NotFound();
        var period = LayoutPeriod.Resolve(c.PeriodEnd, c.PeriodDays, clock.UtcNow);
        var body = LayoutValidator.Parse(layout.Body);
        var composed = await composer.ComposeAsync(owner, body, period, false, layout.Name, ReportLanguage.Resolve(c.Language, body.Language), ct);
        var pdf = await sandbox.RenderPdfAsync(layout.Name, composed.Rendered.Html, composed.Rendered.Css, ct);
        var name = $"{(owner.Project?.Key ?? "overview").ToLowerInvariant()}-report-{LayoutPeriod.Day(period.End)}.pdf";
        var stored = await files.SaveAsync(owner.UserId, owner.Project?.WorkspaceId, name, "application/pdf", pdf.Content, "generated", ct);
        afterRollback.Enqueue($"tasks-layout-pdf:{stored.Id}", _ => files.DeleteAsync(owner.UserId, stored.Id, CancellationToken.None));
        if (c.Snapshot)
            await db.SnapshotInsertAsync(Ids.New(), owner.ProjectId, owner.OwnerUserId, layout.LayoutKey, period.Start, period.End,
                LayoutSnapshotData.Serialize(composed.Data.Items), clock.UtcNow, ct);
        return new LayoutExportResult(stored.Id, stored.Name, stored.MediaType, composed.Rendered.Warnings);
    }
}
