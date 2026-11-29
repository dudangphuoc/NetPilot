using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Ingestion;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("knowledge.manage")]
public sealed record SearchKnowledgeQuery(Guid WorkspaceId, string Query, int Limit) : IQuery<SearchResult>;

public sealed class SearchKnowledgeQueryHandler(KnowledgeSearch search, ICurrentUser user) : IQueryHandler<SearchKnowledgeQuery, SearchResult>
{
    public async ValueTask<SearchResult> Handle(SearchKnowledgeQuery q, CancellationToken ct)
    {
        var (hits, related) = await search.SearchAsync(q.WorkspaceId, user.UserId, null, q.Query, q.Limit, ct);
        return new SearchResult(hits, related);
    }
}
