using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.read")]
public sealed record ListTaskReleasesQuery(Guid WorkspaceId, Guid? ProjectId, string? Version, int Limit) : IQuery<List<ReleaseRow>>;

public sealed class ListTaskReleasesQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListTaskReleasesQuery, List<ReleaseRow>>
{
    public async ValueTask<List<ReleaseRow>> Handle(ListTaskReleasesQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        var version = string.IsNullOrWhiteSpace(q.Version) ? null : q.Version.Trim();
        return await db.ListReleasesAsync(q.WorkspaceId, q.ProjectId, version, Math.Clamp(q.Limit <= 0 ? 50 : q.Limit, 1, 200), ct);
    }
}
