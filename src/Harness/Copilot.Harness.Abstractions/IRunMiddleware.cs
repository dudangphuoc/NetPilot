namespace Copilot.Harness;

public interface IRunMiddleware
{
    ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken);
}
