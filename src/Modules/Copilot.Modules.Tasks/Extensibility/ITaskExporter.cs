namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskExporter
{
    ValueTask<TaskExportResult> ExportAsync(TaskExportRequest request, CancellationToken ct);
}
