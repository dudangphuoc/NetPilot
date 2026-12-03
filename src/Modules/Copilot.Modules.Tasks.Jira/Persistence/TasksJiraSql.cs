using Copilot.Data;

namespace Copilot.Modules.Tasks.Jira.Persistence;

public static partial class TasksJiraSql
{
    [SqlQuery("Tasks_Jira/InsertConnection.sql")]
    public static partial Task InsertConnectionAsync(this IWriteSession db, Guid id, Guid workspaceId, string name, string baseUrl, string authEmail,
        byte[] secret, int keyVersion, string jql, string storyPointField, string issueType, string cron, string timezone, bool enabled,
        DateTimeOffset? nextRunAt, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/UpdateConnection.sql")]
    public static partial Task<int?> UpdateConnectionAsync(this IWriteSession db, Guid workspaceId, Guid id, string name, string baseUrl, string authEmail,
        byte[]? secret, int? keyVersion, string jql, string storyPointField, string issueType, string cron, string timezone, bool enabled,
        DateTimeOffset? nextRunAt, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ConnectionNameTaken.sql")]
    public static partial Task<bool> ConnectionNameTakenAsync(this IReadSession db, Guid workspaceId, string name, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GetConnection.sql")]
    public static partial Task<JiraConnectionRow?> GetConnectionAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ListConnections.sql")]
    public static partial Task<List<JiraConnectionView>> ListConnectionsAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/RequestRun.sql")]
    public static partial Task<int?> RequestRunAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ClaimConnection.sql")]
    public static partial Task<JiraClaimRow?> ClaimConnectionAsync(this IWriteSession db, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Tasks_Jira/StartRun.sql")]
    public static partial Task StartRunAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid connectionId, string trigger, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_Jira/HoldLease.sql")]
    public static partial Task<int> HoldLeaseAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/FinishRun.sql")]
    public static partial Task<int> FinishRunAsync(this IWriteSession db, Guid workspaceId, Guid connectionId, Guid runId, Guid lease, string status,
        DateTimeOffset? cursor, int created, int updated, int unchanged, int failed, string error, DateTimeOffset? nextRunAt, DateTimeOffset startedAt,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/TrimRuns.sql")]
    public static partial Task TrimRunsAsync(this IWriteSession db, Guid workspaceId, Guid connectionId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ListRuns.sql")]
    public static partial Task<List<JiraSyncRunRow>> ListRunsAsync(this IReadSession db, Guid workspaceId, Guid connectionId, int limit, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GetRun.sql")]
    public static partial Task<JiraSyncRunRow?> GetRunAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Jira/LockLink.sql")]
    public static partial Task<JiraLinkRow?> LockLinkAsync(this IWriteSession db, Guid workspaceId, Guid connectionId, string jiraId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/InsertLink.sql")]
    public static partial Task InsertLinkAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid connectionId, string jiraId, string jiraKey, Guid itemId,
        DateTimeOffset jiraUpdated, string baseJson, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/UpdateLink.sql")]
    public static partial Task UpdateLinkAsync(this IWriteSession db, Guid workspaceId, Guid id, string jiraKey, DateTimeOffset jiraUpdated, string baseJson,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/LinkProject.sql")]
    public static partial Task LinkProjectAsync(this IWriteSession db, Guid workspaceId, Guid connectionId, Guid projectId, string jiraProjectKey,
        DateTimeOffset now, CancellationToken ct);
}
