using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Connections the caller can use or manage: own keys, the workspace's (if given) and the instance's
/// (instance admins, or inside a workspace). Hints only.</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListConnectionsQuery(Guid? WorkspaceId) : IQuery<List<ConnectionRow>>;

/// <summary>Handles <see cref="ListConnectionsQuery"/>.</summary>
public sealed class ListConnectionsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<ListConnectionsQuery, List<ConnectionRow>>
{
    public async ValueTask<List<ConnectionRow>> Handle(ListConnectionsQuery q, CancellationToken ct)
    {
        if (q.WorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        return await db.ListConnectionsAsync(q.WorkspaceId, user.UserId, user.IsInstanceAdmin || q.WorkspaceId is not null, ct);
    }
}
