using Copilot.Data;

namespace Copilot.Modules.Tasks.Ai;

public static partial class AiDefaultSql
{
    [SqlQuery("Tasks/AiDefaultGet.sql")]
    public static partial Task<AiDefaultRow?> AiDefaultGetAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks/AiDefaultSet.sql")]
    public static partial Task AiDefaultSetAsync(this IWriteSession db, Guid? connectionId, string? model, Guid? updatedBy, DateTimeOffset now,
        CancellationToken ct);
}
