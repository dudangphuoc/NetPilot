using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record CountGlobalJiraIssuesQuery(Guid Id, Guid? ProjectId, string JiraProjectKey, string Jql) : IQuery<int>;

public sealed class CountGlobalJiraIssuesQueryHandler(IReadSession db, IntegrationsAdmin admin, ProjectAccess access, JiraClientFactory clients, SecretBox box)
    : IQueryHandler<CountGlobalJiraIssuesQuery, int>
{
    public async ValueTask<int> Handle(CountGlobalJiraIssuesQuery q, CancellationToken ct)
    {
        if (q.ProjectId is { } project) await access.RequireAsync(project, ProjectRole.Admin, ct);
        else await admin.RequireAsync(ct);
        var jql = q.Jql.Trim() is { Length: > 0 } custom ? custom : JiraConnectionRules.DefaultJql(JiraConnectionRules.ProjectKeyOf(q.JiraProjectKey));
        jql = JiraConnectionRules.Jql(jql);
        var g = await db.GlobalGetAsync(q.Id, ct) ?? throw SaveGlobalJiraConnectionCommandHandler.NotFound();
        await db.ReleaseAsync(ct);
        return await clients.Create(g.BaseUrl, g.AuthEmail, box.Open(g.Secret, g.KeyVersion, GlobalIntegrations.OwnerId)).CountAsync(jql, ct);
    }
}
