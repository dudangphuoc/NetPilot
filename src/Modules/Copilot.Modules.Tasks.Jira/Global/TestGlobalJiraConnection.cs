using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record TestGlobalJiraConnectionQuery(Guid Id) : IQuery<string>;

public sealed class TestGlobalJiraConnectionQueryHandler(IReadSession db, IntegrationsAdmin admin, JiraClientFactory clients, SecretBox box)
    : IQueryHandler<TestGlobalJiraConnectionQuery, string>
{
    public async ValueTask<string> Handle(TestGlobalJiraConnectionQuery q, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        var g = await db.GlobalGetAsync(q.Id, ct) ?? throw SaveGlobalJiraConnectionCommandHandler.NotFound();
        return await clients.Create(g.BaseUrl, g.AuthEmail, box.Open(g.Secret, g.KeyVersion, GlobalIntegrations.OwnerId)).MyselfAsync(ct);
    }
}
