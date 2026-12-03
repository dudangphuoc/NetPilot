using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.read")]
public sealed record ListTaskItemReleasesQuery(Guid WorkspaceId, Guid ItemId) : IQuery<List<ItemReleaseRow>>;

public sealed class ListTaskItemReleasesQueryHandler(IReadSession db) : IQueryHandler<ListTaskItemReleasesQuery, List<ItemReleaseRow>>
{
    public const int Limit = 100;

    public async ValueTask<List<ItemReleaseRow>> Handle(ListTaskItemReleasesQuery q, CancellationToken ct)
    {
        if (await db.CountEnabledAsync(q.WorkspaceId, TaskFeatures.History, ct) < 2) return [];
        return await db.ListReleasesForItemAsync(q.WorkspaceId, q.ItemId, Limit, ct);
    }
}
