using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed class HistoryReleaseSource(IReadSession db) : ITaskReleaseSource
{
    public async ValueTask<IReadOnlyList<TaskItemRelease>> LatestForItemsAsync(Guid workspaceId, Guid projectId, Guid[] itemIds, CancellationToken ct) =>
        itemIds.Length == 0 ? [] : (IReadOnlyList<TaskItemRelease>)await db.LatestReleasesForItemsAsync(workspaceId, projectId, itemIds, ct);
}
