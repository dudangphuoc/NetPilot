using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record SearchContextQuery(Guid? WorkspaceId, string Query, int Limit) : IQuery<IReadOnlyList<ContextHit>>;

public sealed class SearchContextQueryHandler(IContextReader reader, ICurrentUser user, WorkspaceAuthorizer auth)
    : IQueryHandler<SearchContextQuery, IReadOnlyList<ContextHit>>
{
    public async ValueTask<IReadOnlyList<ContextHit>> Handle(SearchContextQuery q, CancellationToken ct)
    {
        ContextRules.RequireQuery(q.Query);
        await ContextAccess.RequireWorkspaceAsync(auth, q.WorkspaceId, ct);
        return await reader.SearchAsync(new ContextScope(q.WorkspaceId, user.RequireUser()), q.Query, q.Limit <= 0 ? 6 : Math.Min(q.Limit, ContextReader.MaxSearch), ct);
    }
}
