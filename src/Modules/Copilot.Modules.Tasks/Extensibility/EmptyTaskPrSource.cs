namespace Copilot.Modules.Tasks.Extensibility;

public sealed class EmptyTaskPrSource : ITaskPrSource
{
    public ValueTask<IReadOnlyList<TaskPullRequest>> ListMergedAsync(Guid workspaceId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
        ValueTask.FromResult<IReadOnlyList<TaskPullRequest>>([]);

    public ValueTask<IReadOnlyList<TaskPullRequest>> ListForItemAsync(Guid workspaceId, Guid itemId, CancellationToken ct) =>
        ValueTask.FromResult<IReadOnlyList<TaskPullRequest>>([]);
}
