using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Newest runs of a workspace the caller may see (C-42): all with run.read, dev runs + own with run.read.dev,
/// otherwise own; the caller's personal runs when no workspace is given.</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListRunsQuery(Guid? WorkspaceId, RunStatus? Status = null, int Limit = 50) : IQuery<List<RunRow>>;

/// <summary>Handles <see cref="ListRunsQuery"/>.</summary>
public sealed class ListRunsQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<ListRunsQuery, List<RunRow>>
{
    public async ValueTask<List<RunRow>> Handle(ListRunsQuery q, CancellationToken ct)
    {
        var scope = "all";
        if (q.WorkspaceId is { } ws)
        {
            await auth.RequireAsync(ws, "workspace.read", ct);
            scope = await auth.HasAsync(ws, "run.read", ct) ? "all" : await auth.HasAsync(ws, "run.read.dev", ct) ? "dev" : "own";
        }
        return await db.ListRunsAsync(q.WorkspaceId, user.RequireUser(), q.Status, scope, Math.Clamp(q.Limit, 1, 200), ct);
    }
}
