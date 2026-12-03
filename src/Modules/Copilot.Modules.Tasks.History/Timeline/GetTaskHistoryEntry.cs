using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.History.Timeline;

[RequiresPermission("tasks.read")]
public sealed record GetTaskHistoryEntryQuery(Guid WorkspaceId, Guid Id) : IQuery<HistoryEntryView>;

public sealed class GetTaskHistoryEntryQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<GetTaskHistoryEntryQuery, HistoryEntryView>
{
    public async ValueTask<HistoryEntryView> Handle(GetTaskHistoryEntryQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.History, ct);
        var entry = await db.GetEntryAsync(q.WorkspaceId, q.Id, ct) ?? throw new NotFoundException("TASKS_HISTORY_ENTRY_NOT_FOUND", "No such history entry");
        return new HistoryEntryView(entry, entry.Editable ? await db.ListEntryRevisionsAsync(q.WorkspaceId, q.Id, ct) : []);
    }
}
