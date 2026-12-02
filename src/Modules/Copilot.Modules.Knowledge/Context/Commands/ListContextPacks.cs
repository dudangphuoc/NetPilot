using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record ListContextPacksQuery(Guid? WorkspaceId) : IQuery<List<ContextPackView>>;

public sealed class ListContextPacksQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth)
    : IQueryHandler<ListContextPacksQuery, List<ContextPackView>>
{
    public async ValueTask<List<ContextPackView>> Handle(ListContextPacksQuery q, CancellationToken ct)
    {
        await ContextAccess.RequireWorkspaceAsync(auth, q.WorkspaceId, ct);
        var rows = await db.ContextListPacksAsync(q.WorkspaceId, user.RequireUser(), ct);
        var views = new List<ContextPackView>(rows.Count);
        foreach (var row in rows)
            views.Add(new(row, await ContextAccess.CanWriteAsync(user, auth, row.Layer, row.WorkspaceId, row.OwnerUserId, ct)));
        return views;
    }
}
