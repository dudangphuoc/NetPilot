using Copilot.Data;

namespace Copilot.Modules.Tasks.History.Releases;

public static partial class ReleaseDocumentSql
{
    [SqlQuery("Tasks_History/UpsertReleaseDocument.sql")]
    public static partial Task<ReleaseDocumentRow?> UpsertReleaseDocumentAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid releaseId, string kind,
        string body, string draftSource, Guid userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_History/ListReleaseDocuments.sql")]
    public static partial Task<List<ReleaseDocumentRow>> ListReleaseDocumentsAsync(this IReadSession db, Guid workspaceId, Guid releaseId, CancellationToken ct);

    [SqlQuery("Tasks_History/SetReleaseDraftBody.sql")]
    public static partial Task SetReleaseDraftBodyAsync(this IWriteSession db, Guid workspaceId, Guid id, string body, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ListReleaseItemDetails.sql")]
    public static partial Task<List<ReleaseItemDetailRow>> ListReleaseItemDetailsAsync(this IReadSession db, Guid workspaceId, Guid[] ids, CancellationToken ct);

    [SqlQuery("Tasks/LiveItemIds.sql")]
    public static partial Task<List<LiveItemRow>> LiveItemIdsAsync(this IReadSession db, Guid workspaceId, Guid[] ids, CancellationToken ct);

    [SqlQuery("Tasks_Jira/ListReleaseJiraLinks.sql")]
    public static partial Task<List<ReleaseJiraLinkRow>> ListReleaseJiraLinksAsync(this IReadSession db, Guid workspaceId, Guid[] ids, CancellationToken ct);
}
