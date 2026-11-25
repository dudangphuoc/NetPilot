using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Newest runs of a workspace (run.read), or the caller's personal runs when no workspace is given.</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListRunsQuery(Guid? WorkspaceId, RunStatus? Status = null, int Limit = 50) : IQuery<List<RunRow>>;

/// <summary>Handles <see cref="ListRunsQuery"/>.</summary>
public sealed class ListRunsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<ListRunsQuery, List<RunRow>>
{
    public async ValueTask<List<RunRow>> Handle(ListRunsQuery q, CancellationToken ct)
    {
        if (q.WorkspaceId is { } ws) await auth.RequireAsync(ws, "run.read", ct);
        return await db.ListRunsAsync(q.WorkspaceId, user.RequireUser(), q.Status, Math.Clamp(q.Limit, 1, 200), ct);
    }
}
