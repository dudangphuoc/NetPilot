using Copilot.Harness;

namespace Copilot.Scenarios;

public sealed class PolicyVersionsStub(int latest) : IPolicyVersions
{
    public ValueTask<int?> LatestAsync(Guid workspaceId, CancellationToken cancellationToken) => ValueTask.FromResult<int?>(latest);
}
