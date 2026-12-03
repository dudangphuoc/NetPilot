namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskDocumentExporter
{
    ValueTask<TaskExportResult> ExportPdfAsync(TaskDocument document, CancellationToken ct);
}
