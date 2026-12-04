using Copilot.Data;

namespace Copilot.Modules.Tasks.GitHub.Sync;

public static partial class ProjectSyncRequestSql
{
    [SqlQuery("Tasks_github/ProjectSyncRequestGitHub.sql")]
    public static partial Task<ProjectSyncRequestRow?> ProjectSyncRequestGitHubAsync(this IWriteSession db, Guid workspaceId, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_github/ProjectSyncStateGitHub.sql")]
    public static partial Task<ProjectSyncRequestStateRow?> ProjectSyncStateGitHubAsync(this IReadSession db, Guid workspaceId, DateTimeOffset now,
        CancellationToken ct);
}
