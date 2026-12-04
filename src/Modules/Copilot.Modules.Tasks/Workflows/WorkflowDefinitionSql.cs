using Copilot.Data;

namespace Copilot.Modules.Tasks.Workflows;

public static partial class WorkflowDefinitionSql
{
    [SqlQuery("Tasks/WorkflowTransitionList.sql")]
    public static partial Task<List<StatusTransitionRow>> WorkflowTransitionListAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/WorkflowTransitionsReplace.sql")]
    public static partial Task WorkflowTransitionsReplaceAsync(this IWriteSession db, Guid workspaceId, Guid projectId, Guid[] fromIds, Guid[] toIds,
        CancellationToken ct);

    [SqlQuery("Tasks/WorkflowTransitionAllowed.sql")]
    public static partial Task<bool> WorkflowTransitionAllowedAsync(this IReadSession db, Guid workspaceId, Guid projectId, string fromStatus, string toStatus,
        CancellationToken ct);

    [SqlQuery("Tasks/WorkflowRulesReplace.sql")]
    public static partial Task WorkflowRulesReplaceAsync(this IWriteSession db, Guid workspaceId, Guid projectId, Guid fieldId, Guid[] ids, string[] triggers,
        Guid[] optionIds, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/WorkflowStatusCounts.sql")]
    public static partial Task<List<WorkflowStatusCountRow>> WorkflowStatusCountsAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/WorkflowRemapItems.sql")]
    public static partial Task WorkflowRemapItemsAsync(this IWriteSession db, Guid workspaceId, Guid projectId, string[] oldNames, string[] newNames,
        string[] newCategories, DateTimeOffset now, CancellationToken ct);
}
