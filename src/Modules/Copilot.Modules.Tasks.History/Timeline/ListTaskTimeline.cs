using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.History.Timeline;

[RequiresPermission("tasks.read")]
public sealed record ListTaskTimelineQuery(Guid WorkspaceId, Guid? ProjectId, Guid? ItemId, string? Kind, Guid? BeforeId, int Limit) : IQuery<List<EntryRow>>;

public sealed class ListTaskTimelineQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskTimelineQuery, List<EntryRow>>
{
    public async ValueTask<List<EntryRow>> Handle(ListTaskTimelineQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.History, ct);
        var kind = string.IsNullOrWhiteSpace(q.Kind) ? null : q.Kind.Trim().ToLowerInvariant();
        return await db.ListTimelineAsync(q.WorkspaceId, q.ProjectId, q.ItemId, kind, q.BeforeId, Math.Clamp(q.Limit <= 0 ? 50 : q.Limit, 1, 200), ct);
    }
}
