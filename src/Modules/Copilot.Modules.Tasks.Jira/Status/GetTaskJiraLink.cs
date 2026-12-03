using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Status;

[RequiresPermission("tasks.read")]
public sealed record GetTaskJiraLinkQuery(Guid WorkspaceId, Guid ItemId) : IQuery<JiraItemLinkRow?>;

public sealed class GetTaskJiraLinkQueryHandler(ProjectAccess access, IReadSession db) : IQueryHandler<GetTaskJiraLinkQuery, JiraItemLinkRow?>
{
    public async ValueTask<JiraItemLinkRow?> Handle(GetTaskJiraLinkQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return await db.GetItemJiraLinkAsync(q.WorkspaceId, q.ItemId, ct);
    }
}
