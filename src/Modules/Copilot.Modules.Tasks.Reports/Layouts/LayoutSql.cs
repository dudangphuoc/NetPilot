using Copilot.Data;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static partial class LayoutSql
{
    [SqlQuery("Tasks/LayoutLatest.sql")]
    public static partial Task<LayoutRow?> LayoutLatestAsync(this IReadSession db, string layoutKey, Guid? projectId, Guid? ownerUserId, CancellationToken ct);

    [SqlQuery("Tasks/LayoutList.sql")]
    public static partial Task<List<LayoutRow>> LayoutListAsync(this IReadSession db, Guid? projectId, Guid? ownerUserId, CancellationToken ct);

    [SqlQuery("Tasks/LayoutTemplates.sql")]
    public static partial Task<List<LayoutRow>> LayoutTemplatesAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/LayoutInsert.sql")]
    public static partial Task<int> LayoutInsertAsync(this IWriteSession db, Guid id, string layoutKey, Guid? projectId, Guid? ownerUserId, string name, string body,
        bool isTemplate, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/LayoutDelete.sql")]
    public static partial Task<int> LayoutDeleteAsync(this IWriteSession db, string layoutKey, Guid? projectId, Guid? ownerUserId, CancellationToken ct);

    [SqlQuery("Tasks/LayoutItems.sql")]
    public static partial Task<List<LayoutItemRow>> LayoutItemsAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/LayoutFields.sql")]
    public static partial Task<List<LayoutFieldRow>> LayoutFieldsAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);
}
