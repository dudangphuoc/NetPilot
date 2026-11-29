using Copilot.Harness;

namespace Copilot.Scenarios;

public sealed class FixedEnvironments(Func<string, RunEnvironment> make) : IRunEnvironments
{
    public ValueTask<RunEnvironment> GetAsync(Guid? workspaceId, string name, CancellationToken cancellationToken) => ValueTask.FromResult(make(name));
}
