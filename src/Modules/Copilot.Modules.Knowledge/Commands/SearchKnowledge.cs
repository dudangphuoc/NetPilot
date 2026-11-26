using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Ingestion;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>Search playground (DevTools): what the expert's knowledge_search would return for this query.</summary>
[RequiresPermission("run.read")]
public sealed record SearchKnowledgeQuery(Guid WorkspaceId, string Query, int Limit) : IQuery<SearchResult>;

/// <summary>Handles <see cref="SearchKnowledgeQuery"/>.</summary>
public sealed class SearchKnowledgeQueryHandler(KnowledgeSearch search) : IQueryHandler<SearchKnowledgeQuery, SearchResult>
{
    public async ValueTask<SearchResult> Handle(SearchKnowledgeQuery q, CancellationToken ct)
    {
        var (hits, related) = await search.SearchAsync(q.WorkspaceId, null, q.Query, q.Limit, ct);
        return new SearchResult(hits, related);
    }
}
