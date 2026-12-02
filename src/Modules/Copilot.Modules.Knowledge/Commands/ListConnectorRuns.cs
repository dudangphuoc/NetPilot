using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record ListConnectorRunsQuery(Guid WorkspaceId, Guid ConnectorId, int Limit = 20) : IQuery<List<ConnectorRunRow>>;

public sealed class ListConnectorRunsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth)
    : IQueryHandler<ListConnectorRunsQuery, List<ConnectorRunRow>>
{
    public async ValueTask<List<ConnectorRunRow>> Handle(ListConnectorRunsQuery q, CancellationToken ct)
    {
        var connector = await ConnectorAccess.LoadAsync(db, user, auth, q.WorkspaceId, q.ConnectorId, ct);
        return await db.ListConnectorRunsAsync(q.WorkspaceId, connector.Id, Math.Clamp(q.Limit <= 0 ? 20 : q.Limit, 1, 50), ct);
    }
}
