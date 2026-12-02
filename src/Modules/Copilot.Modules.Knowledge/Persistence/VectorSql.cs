using Copilot.Data;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class VectorSql
{
    [SqlQuery("Knowledge/BuiltinSearch.sql")]
    public static partial Task<List<VectorHit>> BuiltinSearchAsync(this IReadSession db, string query, Guid workspaceId, Guid? userId, Guid? threadId, int limit,
        CancellationToken ct);

    [SqlQuery("Knowledge/BuiltinExport.sql")]
    public static partial Task<List<VectorChunk>> BuiltinExportAsync(this IReadSession db, Guid workspaceId, Guid sourceId, CancellationToken ct);

    [SqlQuery("Knowledge/BuiltinCount.sql")]
    public static partial Task<long> BuiltinCountAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/BuiltinDropWorkspace.sql")]
    public static partial Task BuiltinDropWorkspaceAsync(this IWriteSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/SourceNames.sql")]
    public static partial Task<List<SourceNameRow>> SourceNamesAsync(this IReadSession db, Guid[] ids, Guid workspaceId, CancellationToken ct);

    [SqlQuery("VectorStore/EnsureVectorStore.sql")]
    public static partial Task EnsureVectorStoreAsync(this IWriteSession db, string schema, CancellationToken ct);

    [SqlQuery("VectorStore/VectorStoreDeleteSource.sql")]
    public static partial Task VectorStoreDeleteSourceAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, CancellationToken ct);

    [SqlQuery("VectorStore/VectorStoreInsertChunks.sql")]
    public static partial Task VectorStoreInsertChunksAsync(this IWriteSession db, Guid sourceId, Guid workspaceId, Guid? threadId, Guid? ownerUserId,
        bool instanceWide, Guid[] ids, int[] ordinals, string[] texts, string[] textHashes, string[] embeddings, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("VectorStore/VectorStoreSearch.sql")]
    public static partial Task<List<VectorHit>> VectorStoreSearchAsync(this IReadSession db, string query, Guid workspaceId, Guid? userId, Guid? threadId,
        int limit, CancellationToken ct);

    [SqlQuery("VectorStore/VectorStoreExport.sql")]
    public static partial Task<List<VectorChunk>> VectorStoreExportAsync(this IReadSession db, Guid workspaceId, Guid sourceId, CancellationToken ct);

    [SqlQuery("VectorStore/VectorStoreCount.sql")]
    public static partial Task<long> VectorStoreCountAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("VectorStore/VectorStoreDropWorkspace.sql")]
    public static partial Task VectorStoreDropWorkspaceAsync(this IWriteSession db, Guid workspaceId, CancellationToken ct);
}
