namespace Copilot.Harness;

/// <summary>Environments of a workspace (C-33); a workspace without settings gets RunEnvironment.Default.</summary>
public interface IRunEnvironments
{
    ValueTask<RunEnvironment> GetAsync(Guid? workspaceId, string name, CancellationToken cancellationToken);
}
