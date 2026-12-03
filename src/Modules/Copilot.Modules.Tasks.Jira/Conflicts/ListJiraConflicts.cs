using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;

namespace Copilot.Modules.Tasks.Jira.Conflicts;

[RequiresPermission("tasks.read")]
public sealed record ListJiraConflictsQuery(Guid WorkspaceId, Guid? ItemId = null) : IQuery<List<JiraConflictView>>;

public sealed class ListJiraConflictsQueryHandler(ProjectAccess access, IReadSession db) : IQueryHandler<ListJiraConflictsQuery, List<JiraConflictView>>
{
    public async ValueTask<List<JiraConflictView>> Handle(ListJiraConflictsQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        var rows = await db.ListConflictsAsync(q.WorkspaceId, q.ItemId, ct);
        return [.. rows.SelectMany(r => JiraJson.Conflicts(r.Conflict).Where(c => JiraField.All.Contains(c.Key)).OrderBy(c => c.Key, StringComparer.Ordinal)
            .Select(c => new JiraConflictView(r.ItemId, r.JiraKey, c.Key, c.Value.Base, c.Value.Local, c.Value.Remote, r.SyncedAt)))];
    }
}
