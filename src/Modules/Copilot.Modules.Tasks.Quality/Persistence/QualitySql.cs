using Copilot.Data;

namespace Copilot.Modules.Tasks.Quality.Persistence;

public static partial class QualitySql
{
    [SqlQuery("Tasks/ListDoneTaskFacts.sql")]
    public static partial Task<List<DoneTaskRow>> ListDoneTaskFactsAsync(this IReadSession db, Guid workspaceId, Guid? personId, DateTimeOffset from,
        DateTimeOffset to, CancellationToken ct);

    [SqlQuery("Tasks/ListQualityWorkspaces.sql")]
    public static partial Task<List<QualityWorkspaceRow>> ListQualityWorkspacesAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks_Quality/LockQualityMonth.sql")]
    public static partial Task LockQualityMonthAsync(this IWriteSession db, Guid workspaceId, DateOnly month, CancellationToken ct);

    [SqlQuery("Tasks_Quality/DeleteMonthSnapshots.sql")]
    public static partial Task<int> DeleteMonthSnapshotsAsync(this IWriteSession db, Guid workspaceId, DateOnly month, CancellationToken ct);

    [SqlQuery("Tasks_Quality/InsertSnapshots.sql")]
    public static partial Task InsertSnapshotsAsync(this IWriteSession db, Guid workspaceId, DateOnly month, Guid[] personIds, string[] metrics,
        decimal[] values, int[] samples, DateTimeOffset computedAt, CancellationToken ct);

    [SqlQuery("Tasks_Quality/ListSnapshots.sql")]
    public static partial Task<List<SnapshotRow>> ListSnapshotsAsync(this IReadSession db, Guid workspaceId, Guid? personId, DateOnly fromMonth,
        DateOnly toMonth, int limit, CancellationToken ct);

    [SqlQuery("Tasks_Quality/DeleteSnapshotsBefore.sql")]
    public static partial Task<int> DeleteSnapshotsBeforeAsync(this IWriteSession db, Guid workspaceId, DateOnly beforeMonth, CancellationToken ct);

    [SqlQuery("Tasks_Quality/EnsureSchedules.sql")]
    public static partial Task EnsureSchedulesAsync(this IWriteSession db, Guid[] workspaceIds, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Quality/ClaimSchedule.sql")]
    public static partial Task<Guid?> ClaimScheduleAsync(this IWriteSession db, Guid[] workspaceIds, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Tasks_Quality/ReleaseSchedule.sql")]
    public static partial Task ReleaseScheduleAsync(this IWriteSession db, Guid workspaceId, Guid lease, DateTimeOffset nextRunAt, DateTimeOffset now,
        string? lastError, CancellationToken ct);
}
