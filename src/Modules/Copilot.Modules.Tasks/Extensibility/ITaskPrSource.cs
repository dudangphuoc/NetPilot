namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskPrSource
{
    ValueTask<IReadOnlyList<TaskPullRequest>> ListMergedAsync(Guid workspaceId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct);

    ValueTask<IReadOnlyList<TaskPullRequest>> ListForItemAsync(Guid workspaceId, Guid itemId, CancellationToken ct);
}
