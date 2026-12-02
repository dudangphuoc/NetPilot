using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record ListConnectorsQuery(Guid WorkspaceId) : IQuery<List<ConnectorView>>;

public sealed class ListConnectorsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, IClock clock)
    : IQueryHandler<ListConnectorsQuery, List<ConnectorView>>
{
    public async ValueTask<List<ConnectorView>> Handle(ListConnectorsQuery q, CancellationToken ct)
    {
        var canManage = await auth.HasAsync(q.WorkspaceId, "knowledge.manage", ct);
        var isAdmin = (user.IsInstanceAdmin || user.IsSystem) && canManage;
        var rows = await db.ListConnectorsAsync(q.WorkspaceId, canManage, isAdmin, user.UserId ?? Guid.Empty, ct);
        return await ConnectorViews.BuildAsync(db, q.WorkspaceId, rows, clock.UtcNow, ct);
    }
}
