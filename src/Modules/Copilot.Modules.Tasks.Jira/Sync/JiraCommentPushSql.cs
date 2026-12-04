using Copilot.Data;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static partial class JiraCommentPushSql
{
    [SqlQuery("Tasks_Jira/CommentOutbox.sql")]
    public static partial Task CommentOutboxAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid itemId, string op, Guid commentId, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_Jira/CommentPushOps.sql")]
    public static partial Task<List<JiraCommentOpRow>> CommentPushOpsAsync(this IReadSession db, Guid workspaceId, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ProjectSyncRequestJira.sql")]
    public static partial Task<int?> ProjectSyncRequestJiraAsync(this IWriteSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ProjectSyncStateJira.sql")]
    public static partial Task<JiraSyncStateRow?> ProjectSyncStateJiraAsync(this IReadSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct);
}
