using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Ingestion;

public sealed class KnowledgeSearch(EmbeddingClient embeddings, IVectorIndex vectors, IGraphIndex graph)
{
    public async Task<(List<HitRow> Hits, List<string[]> Related)> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, string query, int limit,
        CancellationToken ct)
    {
        var vector = (await embeddings.EmbedAsync([query], ct))[0];
        var hits = await vectors.SearchAsync(workspaceId, userId, threadId, EmbeddingClient.ToVector(vector), Math.Clamp(limit, 1, 20), ct);
        var terms = query.ToLowerInvariant().Split([' ', ',', '.', '?', '!', ';', ':', '\n'], StringSplitOptions.RemoveEmptyEntries);
        var related = await graph.NeighborsAsync(workspaceId, terms, ct);
        return (hits, related);
    }
}
