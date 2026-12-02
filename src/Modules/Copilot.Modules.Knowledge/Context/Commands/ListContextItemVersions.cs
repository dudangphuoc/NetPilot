using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record ListContextItemVersionsQuery(Guid Id) : IQuery<List<ContextVersionRow>>;

public sealed class ListContextItemVersionsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth)
    : IQueryHandler<ListContextItemVersionsQuery, List<ContextVersionRow>>
{
    public async ValueTask<List<ContextVersionRow>> Handle(ListContextItemVersionsQuery q, CancellationToken ct)
    {
        var item = await db.ContextGetItemAsync(q.Id, ct) ?? throw ContextRules.NotFound();
        await ContextAccess.ReadableAsync(db, user, auth, item.PackId, ct);
        return await db.ContextListVersionsAsync(item.Id, ct);
    }
}
