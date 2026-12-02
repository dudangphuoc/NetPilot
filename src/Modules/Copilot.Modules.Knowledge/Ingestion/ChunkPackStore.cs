using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Ingestion;

public sealed class ChunkPackStore(IServiceScopeFactory scopes, IFileBlobStore blobs, IClock clock, ILogger<ChunkPackStore> log)
{
    private const string MediaType = "application/octet-stream";
    private const int ReadAttempts = 4;

    public static string Key(Guid workspaceId, Guid sourceId) => $"knowledge/{workspaceId:D}/{sourceId:D}/{Ids.New():N}.ckp";

    public async Task SaveAsync(Guid workspaceId, Guid sourceId, string contentHash, int chunks, byte[] bytes, CancellationToken ct)
    {
        var key = await blobs.PutObjectAsync(Key(workspaceId, sourceId), bytes, MediaType, ct);
        string? replaced;
        await using (var scope = scopes.CreateAsyncScope())
            replaced = await scope.ServiceProvider.GetRequiredService<IWriteSession>().UpsertPackAsync(workspaceId, sourceId, contentHash, chunks, bytes.LongLength,
                key, key is null ? bytes : null, clock.UtcNow, ct);
        if (replaced is not null && replaced != key) await DeleteObjectAsync(replaced, ct);
    }

    public async Task<bool> InsertIfAbsentAsync(Guid workspaceId, Guid sourceId, string contentHash, IReadOnlyList<VectorChunk> chunks, CancellationToken ct)
    {
        var bytes = ChunkPack.Write(chunks);
        var key = await blobs.PutObjectAsync(Key(workspaceId, sourceId), bytes, MediaType, ct);
        int inserted;
        await using (var scope = scopes.CreateAsyncScope())
            inserted = await scope.ServiceProvider.GetRequiredService<IWriteSession>().InsertPackIfAbsentAsync(workspaceId, sourceId, contentHash, chunks.Count,
                bytes.LongLength, key, key is null ? bytes : null, clock.UtcNow, ct);
        if (inserted == 0 && key is not null) await DeleteObjectAsync(key, ct);
        return inserted == 1;
    }

    public async Task<(List<VectorChunk> Chunks, DateTimeOffset Stamp)?> LoadAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            PackRow? row;
            await using (var scope = scopes.CreateAsyncScope())
                row = await scope.ServiceProvider.GetRequiredService<IReadSession>().GetPackAsync(workspaceId, sourceId, ct);
            if (row is null) return null;
            try
            {
                var bytes = row.Content ?? await blobs.GetAsync(row.BlobKey ?? throw new InvalidOperationException("chunk pack has neither content nor blob key"), ct);
                return (ChunkPack.Read(bytes, row.Chunks), row.CreatedAt);
            }
            catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound && attempt < ReadAttempts - 1)
            {
                log.LogInformation("chunk pack object {Key} was replaced while reading; reading the pack row again", row.BlobKey);
            }
        }
    }

    public async Task<DateTimeOffset?> StampAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IReadSession>().PackStampAsync(workspaceId, sourceId, ct))?.CreatedAt;
    }

    public async Task DeleteAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        string? key;
        await using (var scope = scopes.CreateAsyncScope())
            key = await scope.ServiceProvider.GetRequiredService<IWriteSession>().DeletePackAsync(workspaceId, sourceId, ct);
        if (key is not null) await DeleteObjectAsync(key, ct);
    }

    private async Task DeleteObjectAsync(string key, CancellationToken ct)
    {
        try { await blobs.DeleteObjectAsync(key, ct); }
        catch (HttpRequestException e) { log.LogWarning(e, "deleting chunk pack object {Key} failed; it is orphaned", key); }
    }
}
