namespace Copilot.Harness;

public interface IRunEnvironments
{
    ValueTask<RunEnvironment> GetAsync(Guid? workspaceId, string name, CancellationToken cancellationToken);
}
