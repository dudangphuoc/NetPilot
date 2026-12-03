using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.read")]
public sealed record ListTaskReleasesQuery(Guid WorkspaceId, Guid? ProjectId, string? Version, int Limit) : IQuery<List<ReleaseRow>>;

public sealed class ListTaskReleasesQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskReleasesQuery, List<ReleaseRow>>
{
    public async ValueTask<List<ReleaseRow>> Handle(ListTaskReleasesQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.History, ct);
        var version = string.IsNullOrWhiteSpace(q.Version) ? null : q.Version.Trim();
        return await db.ListReleasesAsync(q.WorkspaceId, q.ProjectId, version, Math.Clamp(q.Limit <= 0 ? 50 : q.Limit, 1, 200), ct);
    }
}
