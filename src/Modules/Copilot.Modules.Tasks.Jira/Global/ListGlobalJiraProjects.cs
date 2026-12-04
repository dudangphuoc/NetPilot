using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record ListGlobalJiraProjectsQuery(Guid Id, Guid? ProjectId = null) : IQuery<List<JiraProjectOption>>;

public sealed class ListGlobalJiraProjectsQueryHandler(IReadSession db, IntegrationsAdmin admin, ProjectAccess access, JiraClientFactory clients, SecretBox box)
    : IQueryHandler<ListGlobalJiraProjectsQuery, List<JiraProjectOption>>
{
    public const int MaxProjects = 1000;

    public async ValueTask<List<JiraProjectOption>> Handle(ListGlobalJiraProjectsQuery q, CancellationToken ct)
    {
        if (q.ProjectId is { } project) await access.RequireAsync(project, ProjectRole.Admin, ct);
        else await admin.RequireAsync(ct);
        var g = await db.GlobalGetAsync(q.Id, ct) ?? throw SaveGlobalJiraConnectionCommandHandler.NotFound();
        await db.ReleaseAsync(ct);
        return await clients.Create(g.BaseUrl, g.AuthEmail, box.Open(g.Secret, g.KeyVersion, GlobalIntegrations.OwnerId)).ProjectsAsync(MaxProjects, ct);
    }
}
