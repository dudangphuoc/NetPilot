using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Jira.Connections;

[RequiresPermission("tasks.admin")]
public sealed record ImportJiraIssuesCommand(Guid WorkspaceId, Guid ConnectionId, string? Jql) : ICommand<JiraSyncRunRow>;

public sealed class ImportJiraIssuesCommandHandler(IWriteSession db, TaskPolicies policies, JiraManualImport import)
    : ICommandHandler<ImportJiraIssuesCommand, JiraSyncRunRow>
{
    public async ValueTask<JiraSyncRunRow> Handle(ImportJiraIssuesCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Jira, ct);
        var connection = await db.GetConnectionAsync(c.WorkspaceId, c.ConnectionId, ct)
            ?? throw new NotFoundException("TASKS_JIRA_CONNECTION_NOT_FOUND", "No such Jira connection");
        var jql = c.Jql?.Trim() is { Length: > 0 } custom ? JiraConnectionRules.Jql(custom) : connection.Jql;
        await db.ReleaseAsync(ct);
        return await import.ImportAsync(connection, jql, ct);
    }
}
