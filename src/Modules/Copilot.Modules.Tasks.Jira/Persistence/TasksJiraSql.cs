using Copilot.Data;

namespace Copilot.Modules.Tasks.Jira.Persistence;

public static partial class TasksJiraSql
{
    [SqlQuery("Tasks_Jira/SiteChangeBlocked.sql")]
    public static partial Task<bool> SiteChangeBlockedAsync(this IReadSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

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

    [SqlQuery("Tasks_Jira/RepointLink.sql")]
    public static partial Task RepointLinkAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid itemId, string jiraKey, DateTimeOffset jiraUpdated,
        string baseJson, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/InsertLink.sql")]
    public static partial Task InsertLinkAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid connectionId, string jiraId, string jiraKey, Guid itemId,
        DateTimeOffset jiraUpdated, string baseJson, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/UpdateLink.sql")]
    public static partial Task UpdateLinkAsync(this IWriteSession db, Guid workspaceId, Guid id, string jiraKey, DateTimeOffset jiraUpdated, string baseJson,
        string? conflict, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/LockLinkByItem.sql")]
    public static partial Task<JiraLinkRow?> LockLinkByItemAsync(this IWriteSession db, Guid workspaceId, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GetProjectLink.sql")]
    public static partial Task<JiraProjectLinkRow?> GetProjectLinkAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/EnqueueOutbox.sql")]
    public static partial Task EnqueueOutboxAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid itemId, Guid? projectId, string[] fields,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ClaimOutbox.sql")]
    public static partial Task<JiraOutboxClaimRow?> ClaimOutboxAsync(this IWriteSession db, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Tasks_Jira/FinishOutbox.sql")]
    public static partial Task FinishOutboxAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, int version, CancellationToken ct);

    [SqlQuery("Tasks_Jira/DeferOutbox.sql")]
    public static partial Task DeferOutboxAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, int attempts, DateTimeOffset nextAt, string error,
        CancellationToken ct);

    [SqlQuery("Tasks_Jira/GetWebhookConnection.sql")]
    public static partial Task<JiraWebhookConnectionRow?> GetWebhookConnectionAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Jira/EnqueueInbox.sql")]
    public static partial Task EnqueueInboxAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid connectionId, string jiraId, string eventName,
        DateTimeOffset now, DateTimeOffset? remoteUpdated, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ClaimInbox.sql")]
    public static partial Task<JiraInboxClaimRow?> ClaimInboxAsync(this IWriteSession db, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Tasks_Jira/FinishInbox.sql")]
    public static partial Task FinishInboxAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, DateTimeOffset receivedAt, CancellationToken ct);

    [SqlQuery("Tasks_Jira/DeferInbox.sql")]
    public static partial Task DeferInboxAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, int attempts, DateTimeOffset nextAt, string error,
        CancellationToken ct);

    [SqlQuery("Tasks_Jira/ListConflicts.sql")]
    public static partial Task<List<JiraConflictRow>> ListConflictsAsync(this IReadSession db, Guid workspaceId, Guid? itemId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/LinkProject.sql")]
    public static partial Task LinkProjectAsync(this IWriteSession db, Guid workspaceId, Guid connectionId, Guid projectId, string jiraProjectKey,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/SetLinkJiraStatus.sql")]
    public static partial Task<bool> SetLinkJiraStatusAsync(this IWriteSession db, Guid workspaceId, Guid id, string status, string category, DateTimeOffset at,
        CancellationToken ct);

    [SqlQuery("Tasks_Jira/GetItemJiraLink.sql")]
    public static partial Task<JiraItemLinkRow?> GetItemJiraLinkAsync(this IReadSession db, Guid workspaceId, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ListTrackedKeys.sql")]
    public static partial Task<List<JiraTrackedKeyRow>> ListTrackedKeysAsync(this IReadSession db, Guid workspaceId, Guid connectionId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ListOutOfScopeLinks.sql")]
    public static partial Task<List<JiraOutOfScopeRow>> ListOutOfScopeLinksAsync(this IReadSession db, Guid workspaceId, Guid connectionId, string[] keepKeys,
        CancellationToken ct);

    [SqlQuery("Iam/ListLiveWorkspaceIds.sql")]
    public static partial Task<List<JiraItemIdRow>> ListLiveWorkspaceIdsAsync(this IReadSession db, Guid[] ids, CancellationToken ct);

    [SqlQuery("Tasks/ListLiveItemIds.sql")]
    public static partial Task<List<JiraItemIdRow>> ListLiveItemIdsAsync(this IReadSession db, Guid workspaceId, Guid[] ids, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ListLinksToPull.sql")]
    public static partial Task<List<JiraPullLinkRow>> ListLinksToPullAsync(this IReadSession db, Guid workspaceId, bool all, Guid[] itemIds, int limit,
        CancellationToken ct);

    [SqlQuery("Tasks/ListProjectItemIds.sql")]
    public static partial Task<List<JiraItemIdRow>> ListProjectItemIdsAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/ProjectOfWorkspace.sql")]
    public static partial Task<JiraItemIdRow?> ProjectOfWorkspaceAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/StartImportRun.sql")]
    public static partial Task StartImportRunAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid connectionId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/FinishImportRun.sql")]
    public static partial Task FinishImportRunAsync(this IWriteSession db, Guid workspaceId, Guid id, string status, int created, int updated, int unchanged,
        int failed, string error, DateTimeOffset now, CancellationToken ct);
}
