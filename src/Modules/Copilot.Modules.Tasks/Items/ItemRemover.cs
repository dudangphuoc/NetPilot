using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Items;

public sealed class ItemRemover(IWriteSession db, IClock clock, TaskNotifier notifier)
{
    public async Task<List<DeletedItemRow>> RemoveAsync(Guid workspaceId, Guid projectId, IReadOnlyCollection<Guid> ids, string source, Guid? actor,
        CancellationToken ct)
    {
        if (!TaskSources.IsKnown(source)) throw new ArgumentOutOfRangeException(nameof(source), source, "Unknown task source");
        if (ids.Count == 0) return [];
        var at = clock.UtcNow;
        var deleted = await db.DeleteItemsAsync(workspaceId, projectId, [.. ids], at, ct);
        if (deleted.Count == 0) return deleted;
        await db.InsertDeleteEventsAsync(workspaceId, [.. deleted.Select(_ => Ids.New())], [.. deleted.Select(d => d.Id)], source, actor, at, ct);
        await notifier.NotifyAsync(db, workspaceId.ToString(), deleted[0].Id.ToString(), "item", ct);
        return deleted;
    }
}
