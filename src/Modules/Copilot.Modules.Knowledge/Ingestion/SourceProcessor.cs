using System.Security.Cryptography;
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
    IVectorIndex vectors, IGraphIndex graph, IClock clock, int graphMaxCalls)
{
    public async Task RunAsync(ClaimedSource s, CancellationToken ct)
    {
        await StageAsync(s.Id, "extract", 0, 0, 0, ct);
        var text = await TextAsync(s, ct);
        var chunks = TextChunker.Split(text);
        if (chunks.Count == 0) throw new InvalidOperationException("no text could be extracted from the document");
        await StageAsync(s.Id, "embed", chunks.Count, 0, 0, ct);
        var hashes = chunks.Select(c => TextHash(embeddings.Model + "\n" + c)).ToArray();
        await vectors.ReplaceSourceAsync(s, await EmbedAsync(s, chunks, hashes, ct), ct);
        await SetContentHashAsync(s, TextHash(string.Join('\n', chunks.Select(TextHash))), ct);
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

    private async Task<List<ChunkInput>> EmbedAsync(ClaimedSource s, List<string> chunks, string[] hashes, CancellationToken ct)
    {
        var known = await vectors.ExistingEmbeddingsAsync(s.WorkspaceId, [.. hashes.Distinct(StringComparer.Ordinal)], ct);
        var missing = Enumerable.Range(0, chunks.Count).Where(i => !known.ContainsKey(hashes[i])).DistinctBy(i => hashes[i]).ToList();
        var fresh = await embeddings.EmbedAsync([.. missing.Select(i => chunks[i])], ct);
        for (var i = 0; i < missing.Count; i++) known[hashes[missing[i]]] = EmbeddingClient.ToVector(fresh[i]);
        return [.. chunks.Select((text, i) => new ChunkInput(i, text, hashes[i], known[hashes[i]]))];
    }

    private async Task<bool> DroppedAsync(ClaimedSource s, CancellationToken ct)
    {
        await using (var scope = scopes.CreateAsyncScope())
            if (await scope.ServiceProvider.GetRequiredService<IReadSession>().GetSourceAsync(s.WorkspaceId, s.Id, ct) is not null) return false;
        await graph.DeleteSourceAsync(s.WorkspaceId, s.Id, ct);
        await vectors.DeleteSourceAsync(s.WorkspaceId, s.Id, ct);
        return true;
    }

    private async Task SetContentHashAsync(ClaimedSource s, string contentHash, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().SetContentHashAsync(s.WorkspaceId, s.Id, contentHash, ct);
    }

    private static string TextHash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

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
