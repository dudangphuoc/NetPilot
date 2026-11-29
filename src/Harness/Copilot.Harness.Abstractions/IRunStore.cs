namespace Copilot.Harness;

public interface IRunStore
{
    ValueTask SaveAsync(RunCheckpoint checkpoint, CancellationToken cancellationToken);

    ValueTask<RunCheckpoint?> LoadAsync(string runId, CancellationToken cancellationToken);
}
