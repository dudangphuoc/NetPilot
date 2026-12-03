using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Extensibility;

public sealed class EmptyTaskDocumentExporter : ITaskDocumentExporter
{
    public ValueTask<TaskExportResult> ExportPdfAsync(TaskDocument document, CancellationToken ct) =>
        throw new PreconditionException("TASKS_EXPORT_UNAVAILABLE", "No exporter is installed (module tasks-reports)");
}
