using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Connections;

[Access(AccessKind.Authenticated)]
public sealed record ListConnectionsQuery(Guid? WorkspaceId) : IQuery<List<ConnectionRow>>;

public sealed class ListConnectionsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<ListConnectionsQuery, List<ConnectionRow>>
{
    public async ValueTask<List<ConnectionRow>> Handle(ListConnectionsQuery q, CancellationToken ct)
    {
        if (q.WorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        return await db.ListConnectionsAsync(q.WorkspaceId, user.UserId, user.IsInstanceAdmin || q.WorkspaceId is not null, ct);
    }
}
