using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Sync;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraProjectSyncSource : IProjectSyncSource
{
    public string Source => TaskSources.Jira;

    public async Task<bool?> RequestAsync(IWriteSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct)
    {
        if (await db.ProjectSyncRequestJiraAsync(workspaceId, now, ct) is not null) return false;
        return await db.ProjectSyncStateJiraAsync(workspaceId, now, ct) is null ? null : true;
    }

    public async Task<ProjectSyncState?> StateAsync(IReadSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct) =>
        await db.ProjectSyncStateJiraAsync(workspaceId, now, ct) is { } r
            ? new ProjectSyncState(Source, ProjectSyncStates.Of(r.Locked, r.Requested, r.Status), r.StartedAt, r.FinishedAt, r.Error, r.Count)
            : null;
}
