using Copilot.Data;

namespace Copilot.Modules.Tasks.Workflows;

public static partial class WorkflowsSql
{
    [SqlQuery("Tasks/WorkflowList.sql")]
    public static partial Task<List<ProjectWorkflow>> WorkflowListAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/WorkflowUpsert.sql")]
    public static partial Task WorkflowUpsertAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid projectId, string trigger, Guid fieldId,
        Guid optionId, bool enabled, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/WorkflowStep.sql")]
    public static partial Task<WorkflowStepRow?> WorkflowStepAsync(this IReadSession db, Guid workspaceId, Guid itemId, string trigger, CancellationToken ct);
}
