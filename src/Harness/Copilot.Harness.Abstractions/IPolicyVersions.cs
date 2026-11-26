namespace Copilot.Harness;

/// <summary>Latest policy pack version of a workspace, for environment views and promotion (C-33).</summary>
public interface IPolicyVersions
{
    ValueTask<int?> LatestAsync(Guid workspaceId, CancellationToken cancellationToken);
}
