using Copilot.Harness;

namespace Copilot.Modules.Runs.Recording;

public sealed class NoBudget : IRunMiddleware
{
    public ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken) => ValueTask.FromResult(RunGate.Open);
}
