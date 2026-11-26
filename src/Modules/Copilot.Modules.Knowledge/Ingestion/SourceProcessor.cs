using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Files.Plugins;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Knowledge.Graph;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Ingestion;

/// <summary>One source through the pipeline. Text: UTF-8 for text formats, the sandbox for documents. Entity
/// extraction reads a few chunks per model call, at most Knowledge:GraphMaxCalls calls per source.</summary>
public sealed class SourceProcessor(IServiceScopeFactory scopes, FileStore files, SandboxClient sandbox, EmbeddingClient embeddings, GraphExtractor extractor,
    GraphStore graph, IClock clock, int graphMaxCalls)
{
    public async Task RunAsync(ClaimedSource s, CancellationToken ct)
    {
        await StageAsync(s.Id, "extract", 0, 0, 0, ct);
        var text = await TextAsync(s, ct);
        var chunks = TextChunker.Split(text);
        if (chunks.Count == 0) throw new InvalidOperationException("no text could be extracted from the document");
        await StageAsync(s.Id, "embed", chunks.Count, 0, 0, ct);
        var vectors = await embeddings.EmbedAsync(chunks, ct);
        await SaveChunksAsync(s, chunks, vectors, ct);
        await graph.DeleteSourceAsync(s.WorkspaceId, s.Id, ct);
        var (entities, relations) = await GraphAsync(s, chunks, ct);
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

    private async Task SaveChunksAsync(ClaimedSource s, List<string> chunks, List<float[]> vectors, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.DeleteChunksAsync(s.Id, ct);
        for (var i = 0; i < chunks.Count; i++)
            await db.InsertChunkAsync(Ids.New(), s.Id, s.WorkspaceId, s.ThreadId, i, chunks[i], EmbeddingClient.ToVector(vectors[i]), clock.UtcNow, ct);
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
            var edges = links.Where(l => known.Contains(l.From) && known.Contains(l.To)).Select(l => new GraphRelation(l.From, l.Type, l.To, s.Id));
            relations += await graph.MergeAsync(s.WorkspaceId, found, edges, ct);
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
