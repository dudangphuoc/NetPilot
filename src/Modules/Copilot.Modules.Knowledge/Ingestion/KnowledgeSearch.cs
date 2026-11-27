using Copilot.Data;
using Copilot.Modules.Knowledge.Graph;
using Copilot.Modules.Knowledge.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Ingestion;

/// <summary>Hybrid retrieval: nearest chunks by embedding (workspace base + the thread's attachments) and the graph
/// neighbours of entities named in the query.</summary>
public sealed class KnowledgeSearch(IServiceScopeFactory scopes, EmbeddingClient embeddings, GraphStore graph)
{
    public async Task<(List<HitRow> Hits, List<string[]> Related)> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, string query, int limit,
        CancellationToken ct)
    {
        var vector = (await embeddings.EmbedAsync([query], ct))[0];
        List<HitRow> hits;
        await using (var scope = scopes.CreateAsyncScope())
            hits = await scope.ServiceProvider.GetRequiredService<IReadSession>().SearchChunksAsync(EmbeddingClient.ToVector(vector), workspaceId, userId, threadId,
                Math.Clamp(limit, 1, 20), ct);
        var terms = query.ToLowerInvariant().Split([' ', ',', '.', '?', '!', ';', ':', '\n'], StringSplitOptions.RemoveEmptyEntries);
        var related = await graph.NeighborsAsync(workspaceId, terms, ct);
        return (hits, related);
    }
}
