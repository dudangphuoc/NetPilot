using Copilot.Data;

namespace Copilot.Modules.Tasks.Attachments;

public static partial class AttachmentSql
{
    [SqlQuery("Tasks/AttachmentCount.sql")]
    public static partial Task<int> AttachmentCountAsync(this IReadSession db, Guid workspaceId, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks/AttachmentInsert.sql")]
    public static partial Task AttachmentInsertAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid itemId, Guid fileId, string name, string mediaType,
        int sizeBytes, bool inline, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/AttachmentList.sql")]
    public static partial Task<List<AttachmentRow>> AttachmentListAsync(this IReadSession db, Guid workspaceId, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks/AttachmentGet.sql")]
    public static partial Task<AttachmentRow?> AttachmentGetAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/AttachmentDelete.sql")]
    public static partial Task AttachmentDeleteAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/AttachmentFileWorkspace.sql")]
    public static partial Task<Guid?> AttachmentFileWorkspaceAsync(this IReadSession db, Guid fileId, CancellationToken ct);
}
