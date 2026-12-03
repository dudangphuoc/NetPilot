using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Jira.Status;

[RequiresPermission("tasks.write")]
public sealed record ListJiraTransitionsQuery(Guid WorkspaceId, Guid ItemId) : IQuery<List<JiraTransition>>;

public sealed class ListJiraTransitionsQueryHandler(IReadSession db, TaskPolicies policies, JiraClientFactory clients)
    : IQueryHandler<ListJiraTransitionsQuery, List<JiraTransition>>
{
    public async ValueTask<List<JiraTransition>> Handle(ListJiraTransitionsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Jira, ct);
        var link = await db.GetItemJiraLinkAsync(q.WorkspaceId, q.ItemId, ct) ?? throw new NotFoundException("TASKS_JIRA_LINK_NOT_FOUND", "This task has no Jira issue");
        var connection = await db.GetConnectionAsync(q.WorkspaceId, link.ConnectionId, ct)
            ?? throw new NotFoundException("TASKS_JIRA_CONNECTION_NOT_FOUND", "No such Jira connection");
        await db.ReleaseAsync(ct);
        return await clients.Open(connection).TransitionsAsync(link.JiraId, ct);
    }
}
