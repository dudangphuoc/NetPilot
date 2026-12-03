using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Handover;

[Access(AccessKind.Authenticated)]
public sealed record ListOrphanedWorkQuery(IReadOnlyList<Guid> ProjectIds) : IQuery<List<OrphanedWork>>;

public sealed class ListOrphanedWorkQueryHandler(IReadSession db, ICurrentUser user, IClock clock) : IQueryHandler<ListOrphanedWorkQuery, List<OrphanedWork>>
{
    public async ValueTask<List<OrphanedWork>> Handle(ListOrphanedWorkQuery q, CancellationToken ct)
    {
        var me = user.RequireUser();
        var scope = (await db.HandoverAdminProjectsAsync(me, user.IsInstanceAdmin, ct))
            .Where(p => user.KeyWorkspaceId is not { } key || key == p.WorkspaceId).Select(p => p.Id).ToHashSet();
        Guid[] projects = q.ProjectIds.Count > 0 ? [.. q.ProjectIds.Where(scope.Contains).Distinct()] : [.. scope];
        if (projects.Length == 0) return [];
        var leavers = (await db.OffboardedPeopleListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        if (leavers.Count == 0) return [];
        var rows = await db.OrphanedWorkListAsync(projects, [.. leavers.Keys], clock.UtcNow, ct);
        return [.. rows.Select(r => new OrphanedWork(r, leavers.GetValueOrDefault(r.UserId, "")))];
    }
}
