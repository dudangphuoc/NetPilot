namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskReleaseSource
{
    ValueTask<IReadOnlyList<TaskItemRelease>> LatestForItemsAsync(Guid workspaceId, Guid projectId, Guid[] itemIds, CancellationToken ct);
}
