using Copilot.Data;

namespace Copilot.Modules.Tasks.Projects;

public static partial class DuplicateSql
{
    [SqlQuery("Tasks/DuplicateSetSource.sql")]
    public static partial Task DuplicateSetSourceAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid sourceProjectId, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateFields.sql")]
    public static partial Task DuplicateFieldsAsync(this IWriteSession db, Guid sourceWorkspaceId, Guid sourceProjectId, Guid targetWorkspaceId,
        Guid targetProjectId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateFieldOptions.sql")]
    public static partial Task DuplicateFieldOptionsAsync(this IWriteSession db, Guid sourceWorkspaceId, Guid sourceProjectId, Guid targetWorkspaceId,
        Guid targetProjectId, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateFieldMap.sql")]
    public static partial Task<List<DuplicateIdRow>> DuplicateFieldMapAsync(this IReadSession db, Guid sourceWorkspaceId, Guid sourceProjectId,
        Guid targetProjectId, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateWorkflows.sql")]
    public static partial Task DuplicateWorkflowsAsync(this IWriteSession db, Guid sourceWorkspaceId, Guid sourceProjectId, Guid targetWorkspaceId,
        Guid targetProjectId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateTransitions.sql")]
    public static partial Task DuplicateTransitionsAsync(this IWriteSession db, Guid sourceWorkspaceId, Guid sourceProjectId, Guid targetWorkspaceId,
        Guid targetProjectId, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateSprints.sql")]
    public static partial Task DuplicateSprintsAsync(this IWriteSession db, Guid sourceWorkspaceId, Guid sourceProjectId, Guid targetWorkspaceId,
        Guid targetProjectId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateBotJobs.sql")]
    public static partial Task DuplicateBotJobsAsync(this IWriteSession db, Guid sourceWorkspaceId, Guid sourceProjectId, Guid targetWorkspaceId,
        Guid targetProjectId, Guid updatedBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateOpenItems.sql")]
    public static partial Task<int> DuplicateOpenItemsAsync(this IWriteSession db, Guid sourceWorkspaceId, Guid sourceProjectId, Guid targetWorkspaceId,
        Guid targetProjectId, string targetKey, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateFieldValues.sql")]
    public static partial Task DuplicateFieldValuesAsync(this IWriteSession db, Guid sourceWorkspaceId, Guid sourceProjectId, Guid targetWorkspaceId,
        Guid targetProjectId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/DuplicateKeyCounter.sql")]
    public static partial Task DuplicateKeyCounterAsync(this IWriteSession db, Guid workspaceId, string prefix, int number, CancellationToken ct);
}
