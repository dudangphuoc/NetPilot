namespace Copilot.Modules.Tasks.Extensibility;

public sealed class EmptyTaskReleaseSource : ITaskReleaseSource
{
    public ValueTask<IReadOnlyList<TaskItemRelease>> LatestForItemsAsync(Guid workspaceId, Guid projectId, Guid[] itemIds, CancellationToken ct) =>
        ValueTask.FromResult<IReadOnlyList<TaskItemRelease>>([]);
}
