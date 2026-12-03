using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Sync;

namespace Copilot.Modules.Tasks.GitHub.Sync;

public sealed class ProjectSyncRequestGitHub : IProjectSyncSource
{
    public string Source => TaskSources.GitHub;

    public async Task<bool?> RequestAsync(IWriteSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct) =>
        await db.ProjectSyncRequestGitHubAsync(workspaceId, now, ct) is { } r && r.Scheduled + r.Locked > 0 ? r.Locked > 0 : null;

    public async Task<ProjectSyncState?> StateAsync(IReadSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct) =>
        await db.ProjectSyncStateGitHubAsync(workspaceId, now, ct) is { Repos: > 0 } r
            ? new ProjectSyncState(Source, ProjectSyncStates.Of(r.Locked, r.Due, r.Status), r.StartedAt, r.FinishedAt, r.Error, r.Count)
            : null;
}
