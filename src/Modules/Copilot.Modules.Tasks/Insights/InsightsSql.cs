using Copilot.Data;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Insights;

public static partial class InsightsSql
{
    [SqlQuery("Tasks/InsightBurnup.sql")]
    public static partial Task<List<InsightBurnupRow>> InsightBurnupAsync(this IReadSession db, Guid workspaceId, Guid projectId, DateOnly fromDay,
        DateOnly toDay, CancellationToken ct);

    [SqlQuery("Tasks/InsightIterations.sql")]
    public static partial Task<List<InsightIterationRow>> InsightIterationsAsync(this IReadSession db, Guid workspaceId, Guid projectId, Guid? iterationId,
        CancellationToken ct);

    [SqlQuery("Tasks/InsightBreakdown.sql")]
    public static partial Task<List<InsightBreakdownRow>> InsightBreakdownAsync(this IReadSession db, Guid workspaceId, Guid projectId, string groupKind,
        Guid? fieldId, CancellationToken ct);
}
