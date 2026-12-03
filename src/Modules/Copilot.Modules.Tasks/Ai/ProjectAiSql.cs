using Copilot.Data;

namespace Copilot.Modules.Tasks.Ai;

public static partial class ProjectAiSql
{
    [SqlQuery("Tasks/ProjectAiGet.sql")]
    public static partial Task<ProjectAiRow?> ProjectAiGetAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/ProjectAiSet.sql")]
    public static partial Task ProjectAiSetAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid? botConnectionId, string? botModel, DateTimeOffset now,
        CancellationToken ct);
}
