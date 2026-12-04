using Copilot.Data;

namespace Copilot.Modules.Tasks.Jira.Persistence;

public static partial class TasksJiraGlobalSql
{
    [SqlQuery("Tasks_Jira/GlobalList.sql")]
    public static partial Task<List<JiraGlobalRow>> GlobalListAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalGet.sql")]
    public static partial Task<JiraGlobalSecretRow?> GlobalGetAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalInsert.sql")]
    public static partial Task GlobalInsertAsync(this IWriteSession db, Guid id, string name, string baseUrl, string authEmail, byte[] secret, byte[] webhookSecret,
        bool webhook, int pollMinutes, int keyVersion, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalUpdate.sql")]
    public static partial Task<int?> GlobalUpdateAsync(this IWriteSession db, Guid id, string name, string baseUrl, string authEmail, byte[] secret,
        byte[] webhookSecret, bool webhook, int pollMinutes, int keyVersion, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalRequestRun.sql")]
    public static partial Task<int?> GlobalRequestRunAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalDelete.sql")]
    public static partial Task<int?> GlobalDeleteAsync(this IWriteSession db, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalNameTaken.sql")]
    public static partial Task<bool> GlobalNameTakenAsync(this IReadSession db, string name, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalHasLinks.sql")]
    public static partial Task<bool> GlobalHasLinksAsync(this IReadSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalWebhookTargets.sql")]
    public static partial Task<List<JiraWebhookTargetRow>> GlobalWebhookTargetsAsync(this IReadSession db, Guid globalConnectionId, string jiraProjectKey,
        CancellationToken ct);

    [SqlQuery("Tasks_Jira/ProjectConnection.sql")]
    public static partial Task<JiraProjectConnectionRow?> ProjectConnectionAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/InsertProjectConnection.sql")]
    public static partial Task InsertProjectConnectionAsync(this IWriteSession db, Guid id, Guid workspaceId, string name, string jql, string storyPointField,
        string issueType, string cron, string timezone, bool enabled, DateTimeOffset? nextRunAt, Guid globalConnectionId, Guid? createdBy, DateTimeOffset now,
        string syncScope, CancellationToken ct);

    [SqlQuery("Tasks_Jira/UpdateProjectConnection.sql")]
    public static partial Task<int?> UpdateProjectConnectionAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid globalConnectionId, string jql,
        string storyPointField, string issueType, string cron, string timezone, bool enabled, DateTimeOffset? nextRunAt, string syncScope, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_Jira/UpsertProjectLink.sql")]
    public static partial Task UpsertProjectLinkAsync(this IWriteSession db, Guid workspaceId, Guid connectionId, Guid projectId, string jiraProjectKey,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/LegacyConnections.sql")]
    public static partial Task<List<JiraLegacyConnectionRow>> LegacyConnectionsAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks_Jira/GlobalByCredential.sql")]
    public static partial Task<Guid?> GlobalByCredentialAsync(this IReadSession db, string baseUrl, string authEmail, CancellationToken ct);

    [SqlQuery("Tasks_Jira/AssignGlobal.sql")]
    public static partial Task AssignGlobalAsync(this IWriteSession db, Guid id, Guid globalConnectionId, CancellationToken ct);
}
