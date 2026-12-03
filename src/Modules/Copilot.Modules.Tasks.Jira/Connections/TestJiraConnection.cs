using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Jira.Connections;

[RequiresPermission("tasks.admin")]
public sealed record TestJiraConnectionQuery(Guid WorkspaceId, Guid Id) : IQuery<string>;

public sealed class TestJiraConnectionQueryHandler(IReadSession db, TaskPolicies policies, JiraClientFactory clients)
    : IQueryHandler<TestJiraConnectionQuery, string>
{
    public async ValueTask<string> Handle(TestJiraConnectionQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Jira, ct);
        var connection = await db.GetConnectionAsync(q.WorkspaceId, q.Id, ct) ?? throw new NotFoundException("TASKS_JIRA_CONNECTION_NOT_FOUND", "No such Jira connection");
        return await clients.Open(connection).MyselfAsync(ct);
    }
}
