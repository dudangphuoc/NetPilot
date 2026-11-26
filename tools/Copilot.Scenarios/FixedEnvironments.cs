using Copilot.Harness;

namespace Copilot.Scenarios;

/// <summary>IRunEnvironments returning one fixed environment per name (budget scenarios).</summary>
public sealed class FixedEnvironments(Func<string, RunEnvironment> make) : IRunEnvironments
{
    public ValueTask<RunEnvironment> GetAsync(Guid? workspaceId, string name, CancellationToken cancellationToken) => ValueTask.FromResult(make(name));
}
