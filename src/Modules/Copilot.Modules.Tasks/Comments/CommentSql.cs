using Copilot.Data;

namespace Copilot.Modules.Tasks.Comments;

public static partial class CommentSql
{
    [SqlQuery("Tasks/CommentGet.sql")]
    public static partial Task<CommentDetailRow?> CommentGetAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/CommentUpdate.sql")]
    public static partial Task CommentUpdateAsync(this IWriteSession db, Guid workspaceId, Guid id, string body, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/CommentDelete.sql")]
    public static partial Task CommentDeleteAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/CommentListV2.sql")]
    public static partial Task<List<CommentListRow>> CommentListV2Async(this IReadSession db, Guid workspaceId, Guid itemId, int limit, CancellationToken ct);

    [SqlQuery("Tasks/CommentUpdateImported.sql")]
    public static partial Task<int> CommentUpdateImportedAsync(this IWriteSession db, Guid workspaceId, Guid itemId, string source, string externalId,
        string body, DateTimeOffset updated, CancellationToken ct);

    [SqlQuery("Tasks/CommentDeleteMissing.sql")]
    public static partial Task<int> CommentDeleteMissingAsync(this IWriteSession db, Guid workspaceId, Guid itemId, string source, string[] keep,
        DateTimeOffset now, CancellationToken ct);
}
