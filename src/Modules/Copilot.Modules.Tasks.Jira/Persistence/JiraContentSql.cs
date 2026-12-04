using Copilot.Data;

namespace Copilot.Modules.Tasks.Jira.Persistence;

public static partial class JiraContentSql
{
    [SqlQuery("Tasks/JiraAttachmentFiles.sql")]
    public static partial Task<List<JiraAttachmentFileRow>> JiraAttachmentFilesAsync(this IReadSession db, Guid workspaceId, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks/JiraAttachmentInsert.sql")]
    public static partial Task<int> JiraAttachmentInsertAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid itemId, Guid fileId, string name,
        string mediaType, int sizeBytes, bool inline, string externalId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Jira/JiraConnectionCreator.sql")]
    public static partial Task<Guid?> JiraConnectionCreatorAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/JiraProjectCreator.sql")]
    public static partial Task<Guid?> JiraProjectCreatorAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks_Jira/JiraLinkedItem.sql")]
    public static partial Task<Guid?> JiraLinkedItemAsync(this IReadSession db, Guid workspaceId, Guid connectionId, string jiraId, CancellationToken ct);
}
