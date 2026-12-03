namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskSyncTarget
{
    ValueTask EnqueueAsync(TaskItemChange change, string source, CancellationToken ct);

    ValueTask JournalAsync(TaskJournalChange change, string source, CancellationToken ct);
}
