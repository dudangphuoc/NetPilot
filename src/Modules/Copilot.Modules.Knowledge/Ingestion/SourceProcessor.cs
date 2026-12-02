using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Files.Plugins;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Knowledge.Graph;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Ingestion;

public sealed class SourceProcessor(IServiceScopeFactory scopes, FileStore files, SandboxClient sandbox, EmbeddingClient embeddings, GraphExtractor extractor,
    IVectorIndex vectors, IGraphIndex graph, ChunkPackStore packs, KnowledgeQuotas quotas, IClock clock, int graphMaxCalls)
{
    public async Task RunAsync(ClaimedSource s, CancellationToken ct)
    {
        await StageAsync(s.Id, "extract", 0, 0, 0, ct);
        var text = await TextAsync(s, ct);
        var chunks = TextChunker.Split(text);
        if (chunks.Count == 0) throw new InvalidOperationException("no text could be extracted from the document");
        await quotas.RequireChunksAsync(s.WorkspaceId, s.Id, chunks.Count, ct);
        await StageAsync(s.Id, "embed", chunks.Count, 0, 0, ct);
        var hashes = chunks.Select(c => ContentHash.Of(embeddings.Model + "\n" + c)).ToArray();
        var embedded = await EmbedAsync(s, chunks, hashes, ct);
        var contentHash = ContentHash.OfChunks(chunks);
        var pack = ChunkPack.Write(embedded);
        await quotas.RequirePackBytesAsync(s.WorkspaceId, s.Id, pack.LongLength, ct);
        await packs.SaveAsync(s.WorkspaceId, s.Id, contentHash, embedded.Count, pack, ct);
        await vectors.ReplaceSourceAsync(s.WorkspaceId, new SourceMeta(s.Id, s.ThreadId, s.OwnerUserId, s.InstanceWide), embedded, ct);
        await SetContentHashAsync(s, contentHash, ct);
        if (await DroppedAsync(s, ct)) return;
        await graph.DeleteSourceAsync(s.WorkspaceId, s.Id, ct);
        var (entities, relations) = await GraphAsync(s, chunks, ct);
        if (await DroppedAsync(s, ct)) return;
        await StageAsync(s.Id, "done", chunks.Count, entities, relations, ct);
    }

    private async Task<string> TextAsync(ClaimedSource s, CancellationToken ct)
    {
        var file = await files.GetAsync(s.CreatedBy, s.FileId, ct);
        if (s.MediaType.StartsWith("text/", StringComparison.Ordinal) || s.MediaType is "application/json")
            return Encoding.UTF8.GetString(file.Content);
        var result = await sandbox.RunAsync("extract_text", new JsonObject { ["file"] = SandboxClient.FileNode(file), ["max_chars"] = 200_000 }, s.CreatedBy, s.WorkspaceId, ct);
        if (result.TryGetProperty("error", out var error)) throw new InvalidOperationException(error.GetString());
        return result.TryGetProperty("text", out var t) ? t.GetString() ?? "" : "";
    }

    private async Task<List<VectorChunk>> EmbedAsync(ClaimedSource s, List<string> chunks, string[] hashes, CancellationToken ct)
    {
        var known = await vectors.ReusableEmbeddingsAsync(s.WorkspaceId, [.. hashes.Distinct(StringComparer.Ordinal)], ct);
        if (await packs.LoadAsync(s.WorkspaceId, s.Id, ct) is { } old)
            foreach (var c in old.Chunks) known.TryAdd(c.TextHash, c.Embedding);
        var missing = Enumerable.Range(0, chunks.Count).Where(i => !known.ContainsKey(hashes[i])).DistinctBy(i => hashes[i]).ToList();
        var fresh = await embeddings.EmbedAsync([.. missing.Select(i => chunks[i])], ct);
        for (var i = 0; i < missing.Count; i++) known[hashes[missing[i]]] = fresh[i];
        return [.. chunks.Select((text, i) => new VectorChunk(Ids.New(), i, text, hashes[i], known[hashes[i]]))];
    }

    private async Task<bool> DroppedAsync(ClaimedSource s, CancellationToken ct)
    {
        await using (var scope = scopes.CreateAsyncScope())
            if (await scope.ServiceProvider.GetRequiredService<IReadSession>().GetSourceAsync(s.WorkspaceId, s.Id, ct) is not null) return false;
        await graph.DeleteSourceAsync(s.WorkspaceId, s.Id, ct);
        await vectors.DeleteSourceAsync(s.WorkspaceId, s.Id, ct);
        await packs.DeleteAsync(s.WorkspaceId, s.Id, ct);
        return true;
    }

    private async Task SetContentHashAsync(ClaimedSource s, string contentHash, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().SetContentHashAsync(s.WorkspaceId, s.Id, contentHash, ct);
    }

    private async Task<(int Entities, int Relations)> GraphAsync(ClaimedSource s, List<string> chunks, CancellationToken ct)
    {
        var scope = new ProviderScope(s.WorkspaceId, s.CreatedBy);
        var batches = chunks.Chunk(3).Take(graphMaxCalls).ToList();
        int entities = 0, relations = 0;
        for (var i = 0; i < batches.Count; i++)
        {
            await StageAsync(s.Id, $"graph {i + 1}/{batches.Count}", chunks.Count, entities, relations, ct);
            var (found, links) = await extractor.ExtractAsync(string.Join("\n\n", batches[i]), scope, ct);
            var known = found.Select(e => e.Key).ToHashSet();
            var edges = links.Where(l => known.Contains(l.From) && known.Contains(l.To)).Select(l => new GraphRelation(l.From, l.Type, l.To)).ToList();
            relations += await graph.MergeAsync(s.WorkspaceId, s.Id, found, edges, ct);
            entities += found.Count;
        }
        return (entities, relations);
    }

    private async Task StageAsync(Guid id, string stage, int chunks, int entities, int relations, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().SetStageAsync(id, stage, chunks, entities, relations, clock.UtcNow, ct);
    }
}
