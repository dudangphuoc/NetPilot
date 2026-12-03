using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Connections;

[RequiresPermission("tasks.read")]
public sealed record ListJiraConnectionsQuery(Guid WorkspaceId) : IQuery<List<JiraConnectionView>>;

public sealed class ListJiraConnectionsQueryHandler(ProjectAccess access, IReadSession db) : IQueryHandler<ListJiraConnectionsQuery, List<JiraConnectionView>>
{
    public async ValueTask<List<JiraConnectionView>> Handle(ListJiraConnectionsQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return await db.ListConnectionsAsync(q.WorkspaceId, ct);
    }
}
