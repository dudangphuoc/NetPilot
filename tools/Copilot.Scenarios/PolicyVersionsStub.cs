using Copilot.Harness;

namespace Copilot.Scenarios;

/// <summary>IPolicyVersions for fixtures without governance: every workspace has policy versions 1…latest.</summary>
public sealed class PolicyVersionsStub(int latest) : IPolicyVersions
{
    public ValueTask<int?> LatestAsync(Guid workspaceId, CancellationToken cancellationToken) => ValueTask.FromResult<int?>(latest);
}
