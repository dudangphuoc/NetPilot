namespace Copilot.Harness;

/// <summary>Persists run checkpoints; in-memory in the harness, Postgres in the Runs module.</summary>
public interface IRunStore
{
    ValueTask SaveAsync(RunCheckpoint checkpoint, CancellationToken cancellationToken);

    ValueTask<RunCheckpoint?> LoadAsync(string runId, CancellationToken cancellationToken);
}
