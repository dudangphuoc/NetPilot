using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Reports.Exports;

[RequiresPermission("tasks.write")]
public sealed record ExportTaskPdfCommand(Guid WorkspaceId, Guid TemplateId, Guid[] ItemIds) : ICommand<TaskExportResult>;

public sealed class ExportTaskPdfCommandHandler(TaskPolicies policies, ITaskExporter exporter) : ICommandHandler<ExportTaskPdfCommand, TaskExportResult>
{
    public async ValueTask<TaskExportResult> Handle(ExportTaskPdfCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Reports, ct);
        return await exporter.ExportAsync(new TaskExportRequest(c.WorkspaceId, c.ItemIds, c.TemplateId, "pdf"), ct);
    }
}
