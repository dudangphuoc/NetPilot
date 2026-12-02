using Copilot.Data;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class KnowledgeSql
{
    [SqlQuery("Knowledge/InsertSource.sql")]
    public static partial Task InsertSourceAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid? threadId, Guid fileId, string name, string mediaType,
        Guid createdBy, DateTimeOffset now, Guid? ownerUserId, bool instanceWide, CancellationToken ct);

    [SqlQuery("Knowledge/ListSources.sql")]
    public static partial Task<List<SourceRow>> ListSourcesAsync(this IReadSession db, Guid workspaceId, string scope, Guid? owner, string query,
        DateTimeOffset? beforeAt, Guid? beforeId, int limit, CancellationToken ct);

    [SqlQuery("Knowledge/SourceCounts.sql")]
    public static partial Task<SourceCountsRow?> SourceCountsAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/GetSource.sql")]
    public static partial Task<SourceRow?> GetSourceAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/AcquireClaimLock.sql")]
    public static partial Task AcquireClaimLockAsync(this IWriteSession db, CancellationToken ct);

    [SqlQuery("Knowledge/ClaimSource.sql")]
    public static partial Task<ClaimedSource?> ClaimSourceAsync(this IWriteSession db, DateTimeOffset now, int workspaceCap, CancellationToken ct);

    [SqlQuery("Knowledge/SetStage.sql")]
    public static partial Task SetStageAsync(this IWriteSession db, Guid id, string stage, int chunks, int entities, int relations, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Knowledge/FinishSource.sql")]
    public static partial Task FinishSourceAsync(this IWriteSession db, Guid id, string status, string error, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/RequeueSource.sql")]
    public static partial Task<int> RequeueSourceAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/DeleteSource.sql")]
    public static partial Task<int> DeleteSourceAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/SetContentHash.sql")]
    public static partial Task SetContentHashAsync(this IWriteSession db, Guid workspaceId, Guid id, string contentHash, CancellationToken ct);

    [SqlQuery("Knowledge/DeleteSourceChunks.sql")]
    public static partial Task DeleteSourceChunksAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, CancellationToken ct);

    [SqlQuery("Knowledge/InsertChunks.sql")]
    public static partial Task InsertChunksAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, Guid[] ids, int[] ordinals, string[] texts,
        string[] textHashes, string[] embeddings, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/ExistingEmbeddings.sql")]
    public static partial Task<List<EmbeddingRow>> ExistingEmbeddingsAsync(this IReadSession db, Guid workspaceId, string[] hashes, CancellationToken ct);

    [SqlQuery("Knowledge/ListChunks.sql")]
    public static partial Task<List<ChunkRow>> ListChunksAsync(this IReadSession db, Guid workspaceId, Guid sourceId, int limit, CancellationToken ct);

    [SqlQuery("Knowledge/SearchChunks.sql")]
    public static partial Task<List<HitRow>> SearchChunksAsync(this IReadSession db, string query, Guid workspaceId, Guid? userId, Guid? threadId, int limit,
        CancellationToken ct);

    [SqlQuery("Knowledge/SearchInstanceChunks.sql")]
    public static partial Task<List<HitRow>> SearchInstanceChunksAsync(this IReadSession db, string query, Guid? userId, Guid? threadId, int limit,
        CancellationToken ct);
}
