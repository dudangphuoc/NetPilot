using System.Collections.Concurrent;

namespace Copilot.Harness;

public sealed class InMemoryRunStore : IRunStore
{
    private readonly ConcurrentDictionary<string, string> _runs = new();

    public ValueTask SaveAsync(RunCheckpoint checkpoint, CancellationToken cancellationToken)
    {
        _runs[checkpoint.RunId] = CheckpointJson.Serialize(checkpoint);
        return ValueTask.CompletedTask;
    }

    public ValueTask<RunCheckpoint?> LoadAsync(string runId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(_runs.TryGetValue(runId, out var json) ? CheckpointJson.Deserialize(json) : null);
}
