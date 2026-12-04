using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record ListGlobalJiraConnectionsQuery : IQuery<List<JiraGlobalView>>;

public sealed class ListGlobalJiraConnectionsQueryHandler(IReadSession db, IntegrationsAdmin admin)
    : IQueryHandler<ListGlobalJiraConnectionsQuery, List<JiraGlobalView>>
{
    public async ValueTask<List<JiraGlobalView>> Handle(ListGlobalJiraConnectionsQuery q, CancellationToken ct)
    {
        var full = await admin.IsAsync(ct);
        return [.. (await db.GlobalListAsync(ct)).Select(g => full
            ? new JiraGlobalView(g.Id, g.Name, g.BaseUrl, g.AuthEmail, g.CreatedAt, g.UpdatedAt, g.Projects, g.Webhook, g.PollMinutes, g.LastSyncAt, g.NextRunAt, g.LastError)
            : new JiraGlobalView(g.Id, g.Name, g.BaseUrl, "", g.CreatedAt, g.UpdatedAt, 0, g.Webhook, g.PollMinutes, null, null))];
    }
}
