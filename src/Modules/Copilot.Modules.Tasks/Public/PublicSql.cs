using Copilot.Data;

namespace Copilot.Modules.Tasks.Public;

public static partial class PublicSql
{
    [SqlQuery("Tasks/PublicProject.sql")]
    public static partial Task<PublicProject?> PublicProjectAsync(this IReadSession db, string slug, CancellationToken ct);

    [SqlQuery("Tasks/PublicDirectory.sql")]
    public static partial Task<List<PublicDirectoryEntry>> PublicDirectoryAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks/PublicLocate.sql")]
    public static partial Task<PublicLocation?> PublicLocateAsync(this IReadSession db, Guid projectId, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks/PublicViews.sql")]
    public static partial Task<List<PublicView>> PublicViewsAsync(this IReadSession db, string slug, CancellationToken ct);

    [SqlQuery("Tasks/PublicItems.sql")]
    public static partial Task<List<PublicItemRow>> PublicItemsAsync(this IReadSession db, string slug, int? number, CancellationToken ct);

    [SqlQuery("Tasks/PublicComments.sql")]
    public static partial Task<List<PublicComment>> PublicCommentsAsync(this IReadSession db, string slug, int number, CancellationToken ct);

    [SqlQuery("Tasks/PublicBurnup.sql")]
    public static partial Task<List<PublicBurnupPoint>> PublicBurnupAsync(this IReadSession db, string slug, DateOnly fromDay, DateOnly toDay,
        CancellationToken ct);

    [SqlQuery("Tasks/PublicBreakdown.sql")]
    public static partial Task<List<PublicBreakdownRow>> PublicBreakdownAsync(this IReadSession db, string slug, CancellationToken ct);

    [SqlQuery("Tasks/PublicReports.sql")]
    public static partial Task<List<PublicReport>> PublicReportsAsync(this IReadSession db, string slug, CancellationToken ct);

    [SqlQuery("Tasks/PublicReport.sql")]
    public static partial Task<PublicReportRow?> PublicReportAsync(this IReadSession db, string slug, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/PublicPublishSet.sql")]
    public static partial Task<ProjectPublishRow?> PublicPublishSetAsync(this IWriteSession db, Guid projectId, bool enabled, string slug, bool showComments,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/PublicPublishSettings.sql")]
    public static partial Task<ProjectPublishRow?> PublicPublishSettingsAsync(this IReadSession db, Guid projectId, CancellationToken ct);
}
