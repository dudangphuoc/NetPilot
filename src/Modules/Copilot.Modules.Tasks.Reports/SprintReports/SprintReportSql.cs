using Copilot.Data;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

public static partial class SprintReportSql
{
    [SqlQuery("Tasks/SprintReportSprints.sql")]
    public static partial Task<List<SprintReportSprintRow>> SprintReportSprintsAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/SprintReportItems.sql")]
    public static partial Task<List<SprintReportItemRow>> SprintReportItemsAsync(this IReadSession db, Guid workspaceId, Guid sprintId, CancellationToken ct);

    [SqlQuery("Tasks/ReleaseNoteTarget.sql")]
    public static partial Task<ReleaseNoteTargetRow?> ReleaseNoteTargetAsync(this IWriteSession db, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks/ReleaseNoteGet.sql")]
    public static partial Task<ReleaseNoteRow?> ReleaseNoteGetAsync(this IReadSession db, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks/ReleaseNoteUpsert.sql")]
    public static partial Task ReleaseNoteUpsertAsync(this IWriteSession db, Guid workspaceId, Guid itemId, string note, Guid updatedBy, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks/SprintGoalUpdate.sql")]
    public static partial Task<int> SprintGoalUpdateAsync(this IWriteSession db, Guid workspaceId, Guid projectId, Guid sprintId, string goal, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks/ReportTemplateList.sql")]
    public static partial Task<List<ReportTemplateRow>> ReportTemplateListAsync(this IReadSession db, Guid ownerUserId, CancellationToken ct);

    [SqlQuery("Tasks/ReportTemplateGet.sql")]
    public static partial Task<ReportTemplateRow?> ReportTemplateGetAsync(this IWriteSession db, Guid id, Guid ownerUserId, CancellationToken ct);

    [SqlQuery("Tasks/ReportTemplateUpsert.sql")]
    public static partial Task<int> ReportTemplateUpsertAsync(this IWriteSession db, Guid id, Guid ownerUserId, string kind, string name, string config,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ReportTemplateDelete.sql")]
    public static partial Task<int> ReportTemplateDeleteAsync(this IWriteSession db, Guid id, Guid ownerUserId, CancellationToken ct);
}
