using Copilot.Data;

namespace Copilot.Modules.Tasks.Reports.Persistence;

public static partial class ReportsSql
{
    [SqlQuery("Tasks_Reports/InsertTemplate.sql")]
    public static partial Task InsertTemplateAsync(this IWriteSession db, Guid id, Guid workspaceId, string name, Guid? sourceFileId, string css, Guid? createdBy,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Reports/InsertSections.sql")]
    public static partial Task InsertSectionsAsync(this IWriteSession db, Guid workspaceId, Guid templateId, Guid[] ids, string[] sectionKeys, int[] positions,
        string[] kinds, string[] titles, string[] htmls, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Reports/ListTemplates.sql")]
    public static partial Task<List<TemplateRow>> ListTemplatesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks_Reports/GetTemplate.sql")]
    public static partial Task<TemplateRow?> GetTemplateAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Reports/LockTemplate.sql")]
    public static partial Task<Guid?> LockTemplateAsync(this IWriteSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_Reports/ListLatestSections.sql")]
    public static partial Task<List<SectionRow>> ListLatestSectionsAsync(this IReadSession db, Guid workspaceId, Guid templateId, CancellationToken ct);

    [SqlQuery("Tasks_Reports/GetLatestSection.sql")]
    public static partial Task<SectionRow?> GetLatestSectionAsync(this IReadSession db, Guid workspaceId, Guid templateId, string sectionKey,
        CancellationToken ct);

    [SqlQuery("Tasks_Reports/InsertSection.sql")]
    public static partial Task InsertSectionAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid templateId, string sectionKey, int version, int position,
        string kind, string title, string html, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Reports/TouchTemplate.sql")]
    public static partial Task TouchTemplateAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_Reports/InsertExport.sql")]
    public static partial Task InsertExportAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid templateId, Guid[] itemIds, string format, Guid fileId,
        string fileName, Guid? createdBy, DateTimeOffset now, CancellationToken ct);
}
