using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record ImportProjectJiraCommand(Guid ProjectId, string? Jql) : ICommand<JiraSyncRunRow>;

public sealed class ImportProjectJiraCommandHandler(IWriteSession db, ProjectAccess access, JiraManualImport import)
    : ICommandHandler<ImportProjectJiraCommand, JiraSyncRunRow>
{
    public async ValueTask<JiraSyncRunRow> Handle(ImportProjectJiraCommand c, CancellationToken ct)
    {
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var link = await db.ProjectConnectionAsync(p.WorkspaceId, p.Id, ct);
        if (link is not { GlobalConnectionId: not null } || await db.GetConnectionAsync(p.WorkspaceId, link.Id, ct) is not { } connection)
            throw new PreconditionException("TASKS_JIRA_PROJECT_UNBOUND", "This project is not bound to a Jira connection yet");
        var jql = c.Jql?.Trim() is { Length: > 0 } custom ? JiraConnectionRules.Jql(custom) : connection.Jql;
        await db.ReleaseAsync(ct);
        return await import.ImportAsync(connection, jql, ct);
    }
}
