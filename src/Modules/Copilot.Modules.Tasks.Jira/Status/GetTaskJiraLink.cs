using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Jira.Status;

[RequiresPermission("tasks.read")]
public sealed record GetTaskJiraLinkQuery(Guid WorkspaceId, Guid ItemId) : IQuery<JiraItemLinkRow?>;

public sealed class GetTaskJiraLinkQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<GetTaskJiraLinkQuery, JiraItemLinkRow?>
{
    public async ValueTask<JiraItemLinkRow?> Handle(GetTaskJiraLinkQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Jira, ct);
        return await db.GetItemJiraLinkAsync(q.WorkspaceId, q.ItemId, ct);
    }
}
