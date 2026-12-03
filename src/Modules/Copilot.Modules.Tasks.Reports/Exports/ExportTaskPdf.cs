using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Reports.Exports;

[RequiresPermission("tasks.write")]
public sealed record ExportTaskPdfCommand(Guid WorkspaceId, Guid TemplateId, Guid[] ItemIds) : ICommand<TaskExportResult>;

public sealed class ExportTaskPdfCommandHandler(ITaskExporter exporter) : ICommandHandler<ExportTaskPdfCommand, TaskExportResult>
{
    public ValueTask<TaskExportResult> Handle(ExportTaskPdfCommand c, CancellationToken ct) =>
        exporter.ExportAsync(new TaskExportRequest(c.WorkspaceId, c.ItemIds, c.TemplateId, "pdf"), ct);
}
