using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record PullJiraIssuesCommand(Guid? GlobalConnectionId, Guid? ProjectId, string Keys) : ICommand<JiraKeyPullResult>;

public sealed class PullJiraIssuesCommandHandler(IWriteSession db, ProjectAccess access, IntegrationsAdmin admin, JiraKeyPull pull)
    : ICommandHandler<PullJiraIssuesCommand, JiraKeyPullResult>
{
    public async ValueTask<JiraKeyPullResult> Handle(PullJiraIssuesCommand c, CancellationToken ct)
    {
        var keys = JiraKeyPull.ParseKeys(c.Keys);
        if (c.ProjectId is not { } projectId)
        {
            await admin.RequireAsync(ct);
            var global = c.GlobalConnectionId ?? throw new InvalidArgumentException("TASKS_JIRA_CONNECTION_NOT_FOUND", "Pick a Jira connection or a project",
                new Dictionary<string, string> { ["global_connection_id"] = "Required without project_id" });
            await db.ReleaseAsync(ct);
            return await pull.PullAsync(global, null, keys, ct);
        }
        var p = await access.RequireAsync(projectId, ProjectRole.Write, ct);
        var link = await db.ProjectConnectionAsync(p.WorkspaceId, p.Id, ct);
        if (link is not { GlobalConnectionId: { } owner } || await db.GetConnectionAsync(p.WorkspaceId, link.Id, ct) is not { } connection)
            throw new PreconditionException("TASKS_JIRA_PROJECT_UNBOUND", "This project is not bound to a Jira connection yet");
        await db.ReleaseAsync(ct);
        return await pull.PullAsync(owner, connection, keys, ct);
    }
}
