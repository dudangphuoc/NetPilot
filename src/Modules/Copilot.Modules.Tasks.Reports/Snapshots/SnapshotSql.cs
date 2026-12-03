using Copilot.Data;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Snapshots;

public static partial class SnapshotSql
{
    [SqlQuery("Tasks/SnapshotInsert.sql")]
    public static partial Task SnapshotInsertAsync(this IWriteSession db, Guid id, Guid? projectId, Guid? ownerUserId, string layoutKey, DateOnly periodStart,
        DateOnly periodEnd, string data, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/SnapshotPrevious.sql")]
    public static partial Task<SnapshotDataRow?> SnapshotPreviousAsync(this IReadSession db, Guid? projectId, Guid? ownerUserId, DateOnly periodStart,
        CancellationToken ct);

    [SqlQuery("Tasks/SnapshotList.sql")]
    public static partial Task<List<SnapshotRow>> SnapshotListAsync(this IReadSession db, Guid? projectId, Guid? ownerUserId, CancellationToken ct);

    [SqlQuery("Tasks/SnapshotGet.sql")]
    public static partial Task<SnapshotRow?> SnapshotGetAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/SnapshotSetPublished.sql")]
    public static partial Task SnapshotSetPublishedAsync(this IWriteSession db, Guid id, bool published, DateTimeOffset now, CancellationToken ct);
}
