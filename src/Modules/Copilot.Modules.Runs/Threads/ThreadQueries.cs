using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

/// <summary>The caller's threads (pinned first, newest), optionally in a workspace and filtered by title.</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListThreadsQuery(Guid? WorkspaceId, string? Search = null, int Limit = 50) : IQuery<List<ThreadRow>>;

/// <summary>Handles <see cref="ListThreadsQuery"/>.</summary>
public sealed class ListThreadsQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListThreadsQuery, List<ThreadRow>>
{
    public async ValueTask<List<ThreadRow>> Handle(ListThreadsQuery q, CancellationToken ct) =>
        await db.ListThreadsAsync(q.WorkspaceId, user.RequireUser(), string.IsNullOrWhiteSpace(q.Search) ? null : q.Search.Trim(), Math.Clamp(q.Limit, 1, 200), ct);
}
