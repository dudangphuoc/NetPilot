using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

[Access(AccessKind.Authenticated, "knowledge.manage")]
public sealed record ListStoresQuery(Guid? WorkspaceId) : IQuery<List<StoreRow>>;

public sealed class ListStoresQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<ListStoresQuery, List<StoreRow>>
{
    public async ValueTask<List<StoreRow>> Handle(ListStoresQuery q, CancellationToken ct)
    {
        var workspace = StoreAccess.Workspace(q.WorkspaceId);
        await StoreAccess.RequireAsync(user, auth, workspace, "knowledge.manage", ct);
        var rows = await db.ListStoresAsync(workspace, ct);
        return user.IsInstanceAdmin || user.IsSystem ? rows : [.. rows.Select(r => r.WorkspaceId is null ? r with { Workspaces = 0 } : r)];
    }
}
