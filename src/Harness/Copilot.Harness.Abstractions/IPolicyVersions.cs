namespace Copilot.Harness;

public interface IPolicyVersions
{
    ValueTask<int?> LatestAsync(Guid workspaceId, CancellationToken cancellationToken);
}
