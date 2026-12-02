using Copilot.Data;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Stores;

public sealed class BuiltinVectorStore(IServiceScopeFactory scopes, IClock clock) : IVectorStore
{
    private const int InsertBatch = 256;

    public Task EnsureAsync(CancellationToken ct) => Task.CompletedTask;

    public async Task ReplaceSourceAsync(Guid workspaceId, SourceMeta source, IReadOnlyList<VectorChunk> chunks, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        await db.DeleteSourceChunksAsync(workspaceId, source.SourceId, ct);
        var now = clock.UtcNow;
        foreach (var batch in chunks.Chunk(InsertBatch))
            await db.InsertChunksAsync(workspaceId, source.SourceId, [.. batch.Select(c => c.Id)], [.. batch.Select(c => c.Ordinal)], [.. batch.Select(c => c.Text)],
                [.. batch.Select(c => c.TextHash)], [.. batch.Select(c => EmbeddingClient.ToVector(c.Embedding))], now, ct);
        await db.CommitAsync(ct);
    }

    public async Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().DeleteSourceChunksAsync(workspaceId, sourceId, ct);
    }

    public async Task<List<VectorHit>> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, float[] vector, int limit, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IReadSession>().BuiltinSearchAsync(EmbeddingClient.ToVector(vector), workspaceId, userId, threadId,
            limit, ct);
    }

    public async Task<List<VectorChunk>> ExportSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IReadSession>().BuiltinExportAsync(workspaceId, sourceId, ct);
    }

    public async Task<long> CountAsync(Guid workspaceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IReadSession>().BuiltinCountAsync(workspaceId, ct);
    }

    public async Task DropWorkspaceAsync(Guid workspaceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().BuiltinDropWorkspaceAsync(workspaceId, ct);
    }

    public async Task<Dictionary<string, float[]>> ExistingEmbeddingsAsync(Guid workspaceId, string[] hashes, CancellationToken ct)
    {
        if (hashes.Length == 0) return [];
        await using var scope = scopes.CreateAsyncScope();
        var rows = await scope.ServiceProvider.GetRequiredService<IReadSession>().ExistingEmbeddingsAsync(workspaceId, hashes, ct);
        return rows.ToDictionary(r => r.TextHash, r => EmbeddingClient.FromVector(r.Embedding), StringComparer.Ordinal);
    }

    public async Task<List<HitRow>> SearchInstanceAsync(Guid? userId, Guid? threadId, float[] vector, int limit, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IReadSession>().SearchInstanceChunksAsync(EmbeddingClient.ToVector(vector), userId, threadId, limit, ct);
    }
}
