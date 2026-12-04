using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectJiraQuery(Guid ProjectId) : IQuery<ProjectJiraView>;

public sealed class GetProjectJiraQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<GetProjectJiraQuery, ProjectJiraView>
{
    public async ValueTask<ProjectJiraView> Handle(GetProjectJiraQuery q, CancellationToken ct)
    {
        var p = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        if (await db.ProjectConnectionAsync(p.WorkspaceId, p.Id, ct) is not { } link
            || (await db.ListConnectionsAsync(p.WorkspaceId, ct)).FirstOrDefault(c => c.Id == link.Id) is not { } c)
            return new(null, null, "", "", "", "", "", "Task", "", "UTC", false, Sync.JiraSyncScopes.Selected);
        return new(c.Id, c.GlobalConnectionId, c.GlobalName, c.BaseUrl, link.JiraProjectKey, c.Jql, c.StoryPointField, c.IssueType, c.Cron, c.Timezone, c.Enabled,
            link.SyncScope);
    }
}
