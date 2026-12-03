using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.History.Timeline;

[RequiresPermission("tasks.read")]
public sealed record SearchTaskHistoryQuery(Guid WorkspaceId, string Query, Guid? ProjectId, int Limit) : IQuery<List<EntryRow>>;

public sealed class SearchTaskHistoryQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<SearchTaskHistoryQuery, List<EntryRow>>
{
    public async ValueTask<List<EntryRow>> Handle(SearchTaskHistoryQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.History, ct);
        var text = q.Query.Trim();
        if (text.Length is 0 or > 500) throw new ValidationException(new Dictionary<string, string> { ["query"] = "1–500 characters" });
        return await db.SearchEntriesAsync(q.WorkspaceId, q.ProjectId, text, Math.Clamp(q.Limit <= 0 ? 20 : q.Limit, 1, 100), ct);
    }
}
