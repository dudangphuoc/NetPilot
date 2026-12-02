using Copilot.Data;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class ContextRunSql
{
    [SqlQuery("Knowledge/ContextRun/RunGeneralItems.sql")]
    public static partial Task<List<ContextRunItemRow>> RunGeneralItemsAsync(this IReadSession db, Guid? workspaceId, Guid userId, int limit,
        CancellationToken ct);

    [SqlQuery("Knowledge/ContextRun/RunMcpItems.sql")]
    public static partial Task<List<ContextRunMcpRow>> RunMcpItemsAsync(this IReadSession db, string[] servers, int maxChars, Guid? workspaceId, Guid userId,
        int limit, CancellationToken ct);

    [SqlQuery("Knowledge/ContextRun/RunItemDistances.sql")]
    public static partial Task<List<ContextRunDistanceRow>> RunItemDistancesAsync(this IReadSession db, string query, Guid[] ids, CancellationToken ct);

    [SqlQuery("Knowledge/ContextRun/RunTouchItems.sql")]
    public static partial Task<int> RunTouchItemsAsync(this IWriteSession db, DateTimeOffset now, Guid[] ids, CancellationToken ct);
}
