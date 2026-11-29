using Copilot.Data;

namespace Copilot.Spikes.Mem;

public sealed record ChunkHit(string SourceId, string Text, float Score, float[] Embedding);

public static partial class MemSql
{
    [SqlQuery("Mem/CreateSchema.sql")]
    public static partial Task CreateSchemaAsync(this IWriteSession db, CancellationToken ct);

    [SqlQuery("Mem/InsertChunk.sql")]
    public static partial Task InsertChunkAsync(this IWriteSession db, Guid id, Guid workspaceId, string sourceId, string text, float[] embedding, CancellationToken ct);

    [SqlQuery("Mem/SearchChunks.sql")]
    public static partial Task<List<ChunkHit>> SearchChunksAsync(this IReadSession db, float[] query, Guid workspaceId, int topK, CancellationToken ct);
}
