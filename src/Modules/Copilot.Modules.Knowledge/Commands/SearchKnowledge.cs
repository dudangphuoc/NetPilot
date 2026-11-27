using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Ingestion;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>Search playground (Admin Dashboard): what the expert's knowledge_search would return for this query (shared
/// base plus the caller's own private documents).</summary>
[RequiresPermission("knowledge.manage")]
public sealed record SearchKnowledgeQuery(Guid WorkspaceId, string Query, int Limit) : IQuery<SearchResult>;

/// <summary>Handles <see cref="SearchKnowledgeQuery"/>.</summary>
public sealed class SearchKnowledgeQueryHandler(KnowledgeSearch search, ICurrentUser user) : IQueryHandler<SearchKnowledgeQuery, SearchResult>
{
    public async ValueTask<SearchResult> Handle(SearchKnowledgeQuery q, CancellationToken ct)
    {
        var (hits, related) = await search.SearchAsync(q.WorkspaceId, user.UserId, null, q.Query, q.Limit, ct);
        return new SearchResult(hits, related);
    }
}
