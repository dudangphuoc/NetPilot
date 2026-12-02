using System.Security.Cryptography;
using System.Text;
using Copilot.Data;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Context;

public sealed class ContextEmbedder(IServiceScopeFactory scopes, EmbeddingClient embeddings, ContextSettingsCache settings, IClock clock,
    ILogger<ContextEmbedder> log)
{
    public async Task<bool> EmbedNextAsync(CancellationToken ct)
    {
        ContextClaimRow? claim;
        await using (var scope = scopes.CreateAsyncScope())
            claim = await scope.ServiceProvider.GetRequiredService<IWriteSession>().ContextClaimEmbedAsync(clock.UtcNow, ct);
        if (claim is null) return false;
        try { await StoreAsync(claim, ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "context item {Item} embedding failed", claim.Id);
            var error = e.Message.Length > 500 ? e.Message[..500] : e.Message;
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IWriteSession>().ContextFailEmbedAsync(claim.Id, error, clock.UtcNow, claim.LockedAt, CancellationToken.None);
        }
        return true;
    }

    public async Task<int> MarkStaleAsync(CancellationToken ct)
    {
        var days = (await settings.GetAsync(ct)).StaleDays;
        if (days <= 0) return 0;
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IWriteSession>().ContextMarkStaleAsync(clock.UtcNow.AddDays(-days), ct);
    }

    private async Task StoreAsync(ContextClaimRow claim, CancellationToken ct)
    {
        var texts = TextChunker.Split(claim.Title + "\n" + claim.Summary + "\n\n" + claim.Content);
        var hashes = texts.Select(t => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(t)))).ToArray();
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        var known = (await db.ContextExistingChunksAsync(claim.Id, hashes, ct)).ToDictionary(r => r.TextHash, r => r.Embedding, StringComparer.Ordinal);
        await db.ReleaseAsync(ct);
        var missing = texts.Where((_, i) => !known.ContainsKey(hashes[i])).Distinct(StringComparer.Ordinal).ToList();
        if (missing.Count > 0)
        {
            var vectors = await embeddings.EmbedAsync(missing, ct);
            for (var i = 0; i < missing.Count; i++)
                known[Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(missing[i])))] = EmbeddingClient.ToVector(vectors[i]);
        }
        await WriteChunksAsync(db, claim, texts, hashes, known, ct);
    }

    private static async Task WriteChunksAsync(IWriteSession db, ContextClaimRow claim, List<string> texts, string[] hashes, Dictionary<string, string> known,
        CancellationToken ct)
    {
        await db.BeginAsync(ct);
        if (await db.ContextFinishEmbedAsync(claim.Id, claim.Version, claim.LockedAt, ct) == 0)
        {
            await db.RollbackAsync(ct);
            await db.ContextReleaseEmbedAsync(claim.Id, claim.LockedAt, ct);
            return;
        }
        await db.ContextDeleteChunksAsync(claim.Id, ct);
        await db.ContextInsertChunksAsync(claim.Id, [.. Enumerable.Range(0, texts.Count)], [.. texts], hashes, [.. hashes.Select(h => known[h])], ct);
        await db.CommitAsync(ct);
    }
}
