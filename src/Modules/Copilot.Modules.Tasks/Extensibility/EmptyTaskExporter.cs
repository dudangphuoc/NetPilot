using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Extensibility;

public sealed class EmptyTaskExporter : ITaskExporter
{
    public ValueTask<TaskExportResult> ExportAsync(TaskExportRequest request, CancellationToken ct) =>
        throw new PreconditionException("TASKS_EXPORT_UNAVAILABLE", "No exporter is installed (module tasks-reports)");
}
