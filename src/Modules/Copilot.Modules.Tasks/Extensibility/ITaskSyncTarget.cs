namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskSyncTarget
{
    ValueTask EnqueueAsync(TaskItemChange change, string source, CancellationToken ct);
}
