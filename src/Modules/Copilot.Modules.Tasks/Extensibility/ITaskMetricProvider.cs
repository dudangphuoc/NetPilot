namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskMetricProvider
{
    ValueTask<IReadOnlyList<TaskMetricValue>> ComputeAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct);
}
