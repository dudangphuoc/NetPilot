using Copilot.Data;

namespace Copilot.Modules.Tasks.Views;

public static partial class ViewsSql
{
    [SqlQuery("Tasks/ViewList.sql")]
    public static partial Task<List<ViewRow>> ViewListAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/ViewGet.sql")]
    public static partial Task<ViewRow?> ViewGetAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/ViewInsert.sql")]
    public static partial Task ViewInsertAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid projectId, string name, string layout, string config,
        Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ViewUpdate.sql")]
    public static partial Task ViewUpdateAsync(this IWriteSession db, Guid workspaceId, Guid id, string name, string layout, int position, string config,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ViewDelete.sql")]
    public static partial Task ViewDeleteAsync(this IWriteSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/ViewCount.sql")]
    public static partial Task<int> ViewCountAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/ListProjectItems.sql")]
    public static partial Task<List<ViewItemRow>> ListProjectItemsAsync(this IReadSession db, Guid workspaceId, Guid projectId, string groupKind,
        Guid? groupFieldId, bool roadmapIteration, Guid? startFieldId, Guid? targetFieldId, string[] statuses, bool? closed, string[] labels,
        bool assigneeFilter, bool me, Guid? userId, string[] assignees, bool iterationFilter, bool currentIteration, DateOnly today, string[] iterations,
        string[] terms, int[] fieldGroups, string[] fieldNames, string[] fieldValues, string[] qStatuses, string[] qLabels, bool qAssigneeFilter,
        bool qMe, Guid[] qAssigneeIds, string[] qPriorities, string[] qTypes, bool qIterationFilter, bool qCurrentIteration, Guid[] qIterationIds,
        DateOnly? dueFrom, DateOnly? dueTo, bool desc, string sort, int limit, int offset, CancellationToken ct);
}
