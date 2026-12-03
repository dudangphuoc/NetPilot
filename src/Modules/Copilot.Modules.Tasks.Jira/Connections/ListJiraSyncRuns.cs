using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Connections;

[RequiresPermission("tasks.read")]
public sealed record ListJiraSyncRunsQuery(Guid WorkspaceId, Guid ConnectionId, int Limit) : IQuery<List<JiraSyncRunRow>>;

public sealed class ListJiraSyncRunsQueryHandler(IReadSession db) : IQueryHandler<ListJiraSyncRunsQuery, List<JiraSyncRunRow>>
{
    public async ValueTask<List<JiraSyncRunRow>> Handle(ListJiraSyncRunsQuery q, CancellationToken ct)
    {
        return await db.ListRunsAsync(q.WorkspaceId, q.ConnectionId, Math.Clamp(q.Limit <= 0 ? 20 : q.Limit, 1, 50), ct);
    }
}
