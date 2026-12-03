using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Sync;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectSyncStateQuery(Guid ProjectId) : IQuery<List<ProjectSyncState>>;

public sealed class GetProjectSyncStateQueryHandler(IReadSession db, IClock clock, ProjectAccess access, IEnumerable<IProjectSyncSource> sources)
    : IQueryHandler<GetProjectSyncStateQuery, List<ProjectSyncState>>
{
    public async ValueTask<List<ProjectSyncState>> Handle(GetProjectSyncStateQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Admin, ct);
        var states = new List<ProjectSyncState>();
        foreach (var source in sources.OrderBy(s => s.Source, StringComparer.Ordinal))
            if (await source.StateAsync(db, project.WorkspaceId, clock.UtcNow, ct) is { } state) states.Add(state);
        return states;
    }
}
