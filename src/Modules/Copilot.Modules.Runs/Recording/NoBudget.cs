using Copilot.Harness;

namespace Copilot.Modules.Runs.Recording;

/// <summary>Run gate used when no environment store is registered (hosts without the agents module).</summary>
public sealed class NoBudget : IRunMiddleware
{
    public ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken) => ValueTask.FromResult(RunGate.Open);
}
