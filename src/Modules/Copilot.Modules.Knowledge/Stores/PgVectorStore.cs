using Copilot.Data;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Npgsql;

namespace Copilot.Modules.Knowledge.Stores;

public sealed class PgVectorStore(NpgsqlDataSource source, string schema, IClock clock) : IVectorStore, IDisposable
{
    private const int InsertBatch = 256;
    private readonly DataSources _sources = new(source, source);

    public async Task EnsureAsync(CancellationToken ct)
    {
        await using var db = new WriteSession(_sources);
        await db.BeginAsync(ct);
        await db.EnsureVectorStoreAsync(schema, ct);
        await db.CommitAsync(ct);
    }

    public async Task ReplaceSourceAsync(Guid workspaceId, SourceMeta source, IReadOnlyList<VectorChunk> chunks, CancellationToken ct)
    {
        await using var db = new WriteSession(_sources);
        await db.BeginAsync(ct);
        await db.VectorStoreDeleteSourceAsync(workspaceId, source.SourceId, ct);
        var now = clock.UtcNow;
        foreach (var batch in chunks.Chunk(InsertBatch))
            await db.VectorStoreInsertChunksAsync(source.SourceId, workspaceId, source.ThreadId, source.OwnerUserId, source.InstanceWide, [.. batch.Select(c => c.Id)],
                [.. batch.Select(c => c.Ordinal)], [.. batch.Select(c => c.Text)], [.. batch.Select(c => c.TextHash)],
                [.. batch.Select(c => EmbeddingClient.ToVector(c.Embedding))], now, ct);
        await db.CommitAsync(ct);
    }

    public async Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        await using var db = new WriteSession(_sources);
        await db.VectorStoreDeleteSourceAsync(workspaceId, sourceId, ct);
    }

    public async Task<List<VectorHit>> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, float[] vector, int limit, CancellationToken ct)
    {
        await using var db = new WriteSession(_sources);
        return await db.VectorStoreSearchAsync(EmbeddingClient.ToVector(vector), workspaceId, userId, threadId, limit, ct);
    }

    public async Task<List<VectorChunk>> ExportSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        await using var db = new WriteSession(_sources);
        return await db.VectorStoreExportAsync(workspaceId, sourceId, ct);
    }

    public async Task<long> CountAsync(Guid workspaceId, CancellationToken ct)
    {
        await using var db = new WriteSession(_sources);
        return await db.VectorStoreCountAsync(workspaceId, ct);
    }

    public async Task DropWorkspaceAsync(Guid workspaceId, CancellationToken ct)
    {
        await using var db = new WriteSession(_sources);
        await db.VectorStoreDropWorkspaceAsync(workspaceId, ct);
    }

    public void Dispose() => source.Dispose();
}
