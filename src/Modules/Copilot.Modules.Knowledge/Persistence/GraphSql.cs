using Copilot.Data;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class GraphSql
{
    [SqlQuery("Knowledge/AcquireGraphLock.sql")]
    public static partial Task AcquireGraphLockAsync(this IWriteSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/UpsertEntities.sql")]
    public static partial Task UpsertEntitiesAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, Guid[] ids, string[] keys, string[] names,
        string[] types, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/InsertRelations.sql")]
    public static partial Task<int> InsertRelationsAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, string[] fromKeys, string[] types,
        string[] toKeys, CancellationToken ct);

    [SqlQuery("Knowledge/DeleteSourceGraph.sql")]
    public static partial Task DeleteSourceGraphAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, CancellationToken ct);

    [SqlQuery("Knowledge/GraphNeighbors.sql")]
    public static partial Task<List<NeighborRow>> GraphNeighborsAsync(this IReadSession db, Guid workspaceId, string[] patterns, CancellationToken ct);

    [SqlQuery("Knowledge/GraphCounts.sql")]
    public static partial Task<GraphCountsRow?> GraphCountsAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/GraphTypes.sql")]
    public static partial Task<List<GraphTypeRow>> GraphTypesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/GraphNodes.sql")]
    public static partial Task<List<GraphNodeRow>> GraphNodesAsync(this IReadSession db, Guid workspaceId, string[] types, string query, Guid? sourceId,
        int limit, CancellationToken ct);

    [SqlQuery("Knowledge/GraphFocusNodes.sql")]
    public static partial Task<List<GraphNodeRow>> GraphFocusNodesAsync(this IReadSession db, Guid workspaceId, string focus, int limit, CancellationToken ct);

    [SqlQuery("Knowledge/GraphEdges.sql")]
    public static partial Task<List<GraphEdgeRow>> GraphEdgesAsync(this IReadSession db, Guid workspaceId, string[] keys, CancellationToken ct);
}
