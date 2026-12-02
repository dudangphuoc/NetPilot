using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record ListContextItemsQuery(Guid PackId, string Kind, string Query, string After, int Limit) : IQuery<ContextItemPage>;

public sealed class ListContextItemsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<ListContextItemsQuery, ContextItemPage>
{
    public async ValueTask<ContextItemPage> Handle(ListContextItemsQuery q, CancellationToken ct)
    {
        var pack = await ContextAccess.ReadableAsync(db, user, auth, q.PackId, ct);
        var limit = q.Limit <= 0 ? 100 : Math.Min(q.Limit, 200);
        var rows = await db.ContextListItemsAsync(pack.Id, q.Kind, q.Query, q.After, limit + 1, ct);
        var page = rows.Take(limit).Select(r => ContextItemView.Of(pack, r)).ToList();
        return new(page, rows.Count > limit ? page[^1].Item.Path : "");
    }
}
