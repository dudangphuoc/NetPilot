namespace Copilot.Harness;

/// <summary>Checks a run before its first model call (kill-switch, budget, quota).</summary>
public interface IRunMiddleware
{
    ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken);
}
