using Copilot.Data;

namespace Copilot.Modules.Tasks.Persistence;

public static partial class FieldsSql
{
    [SqlQuery("Tasks/FieldList.sql")]
    public static partial Task<List<FieldRow>> FieldListAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/FieldGet.sql")]
    public static partial Task<FieldRow?> FieldGetAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/FieldInsert.sql")]
    public static partial Task FieldInsertAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid projectId, string name, string kind, string settings,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/FieldUpdate.sql")]
    public static partial Task FieldUpdateAsync(this IWriteSession db, Guid workspaceId, Guid id, string name, int position, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/FieldDelete.sql")]
    public static partial Task FieldDeleteAsync(this IWriteSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/FieldNameTaken.sql")]
    public static partial Task<bool> FieldNameTakenAsync(this IReadSession db, Guid workspaceId, Guid projectId, string name, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/FieldKindCount.sql")]
    public static partial Task<int> FieldKindCountAsync(this IReadSession db, Guid workspaceId, Guid projectId, string kind, CancellationToken ct);

    [SqlQuery("Tasks/FieldOptionsList.sql")]
    public static partial Task<List<FieldOptionRow>> FieldOptionsListAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/FieldOptionGet.sql")]
    public static partial Task<FieldOptionRow?> FieldOptionGetAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/FieldOptionsReplace.sql")]
    public static partial Task FieldOptionsReplaceAsync(this IWriteSession db, Guid workspaceId, Guid fieldId, Guid[] ids, string[] names, string[] colors,
        string?[] categories, CancellationToken ct);

    [SqlQuery("Tasks/FieldStatusOption.sql")]
    public static partial Task<FieldStatusRow?> FieldStatusOptionAsync(this IReadSession db, Guid workspaceId, Guid projectId, string status, CancellationToken ct);

    [SqlQuery("Tasks/FieldValueGet.sql")]
    public static partial Task<FieldValueRow?> FieldValueGetAsync(this IReadSession db, Guid workspaceId, Guid itemId, Guid fieldId, CancellationToken ct);

    [SqlQuery("Tasks/FieldValueUpsert.sql")]
    public static partial Task FieldValueUpsertAsync(this IWriteSession db, Guid workspaceId, Guid itemId, Guid fieldId, string? textValue, decimal? numberValue,
        DateOnly? dateValue, Guid? optionId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/FieldValueDelete.sql")]
    public static partial Task FieldValueDeleteAsync(this IWriteSession db, Guid workspaceId, Guid itemId, Guid fieldId, CancellationToken ct);

    [SqlQuery("Tasks/FieldValuesForItems.sql")]
    public static partial Task<List<FieldValueRow>> FieldValuesForItemsAsync(this IReadSession db, Guid workspaceId, Guid[] itemIds, CancellationToken ct);

    [SqlQuery("Tasks/FieldSubIssues.sql")]
    public static partial Task<List<FieldSubIssuesRow>> FieldSubIssuesAsync(this IReadSession db, Guid workspaceId, Guid[] itemIds, CancellationToken ct);

    [SqlQuery("Tasks/FieldItemParent.sql")]
    public static partial Task<Guid?> FieldItemParentAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/FieldSetParent.sql")]
    public static partial Task FieldSetParentAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid? parentId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/FieldParentCycle.sql")]
    public static partial Task<bool> FieldParentCycleAsync(this IReadSession db, Guid workspaceId, Guid id, Guid parentId, CancellationToken ct);

    [SqlQuery("Tasks/FieldIterationTail.sql")]
    public static partial Task<FieldIterationTailRow?> FieldIterationTailAsync(this IReadSession db, Guid workspaceId, Guid fieldId, CancellationToken ct);
}
