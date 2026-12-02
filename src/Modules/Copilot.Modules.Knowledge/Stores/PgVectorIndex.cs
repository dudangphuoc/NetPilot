using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Stores;

public sealed class PgVectorIndex(IServiceScopeFactory scopes, IClock clock) : IVectorIndex
{
    private const int InsertBatch = 256;

    public async Task ReplaceSourceAsync(ClaimedSource source, IReadOnlyList<ChunkInput> chunks, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        await db.DeleteSourceChunksAsync(source.WorkspaceId, source.Id, ct);
        var now = clock.UtcNow;
        foreach (var batch in chunks.Chunk(InsertBatch))
            await db.InsertChunksAsync(source.WorkspaceId, source.Id, [.. batch.Select(_ => Ids.New())], [.. batch.Select(c => c.Ordinal)],
                [.. batch.Select(c => c.Text)], [.. batch.Select(c => c.TextHash)], [.. batch.Select(c => c.Embedding)], now, ct);
        await db.CommitAsync(ct);
    }

    public async Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().DeleteSourceChunksAsync(workspaceId, sourceId, ct);
    }

    public async Task<Dictionary<string, string>> ExistingEmbeddingsAsync(Guid workspaceId, string[] hashes, CancellationToken ct)
    {
        if (hashes.Length == 0) return [];
        await using var scope = scopes.CreateAsyncScope();
        var rows = await scope.ServiceProvider.GetRequiredService<IReadSession>().ExistingEmbeddingsAsync(workspaceId, hashes, ct);
        return rows.ToDictionary(r => r.TextHash, r => r.Embedding, StringComparer.Ordinal);
    }

    public async Task<List<HitRow>> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, string vector, int limit, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var local = await db.SearchChunksAsync(vector, workspaceId, userId, threadId, limit, ct);
        var shared = await db.SearchInstanceChunksAsync(vector, userId, threadId, limit, ct);
        return [.. local.Concat(shared).DistinctBy(h => h.Id).OrderByDescending(h => h.Score).Take(limit)];
    }
}
