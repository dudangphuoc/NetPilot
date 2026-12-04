using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectJoinRequestsQuery(Guid ProjectId) : IQuery<List<ProjectJoinRequestView>>;

public sealed class ListProjectJoinRequestsQueryHandler(IReadSession db, IClock clock, ProjectAccess access)
    : IQueryHandler<ListProjectJoinRequestsQuery, List<ProjectJoinRequestView>>
{
    public async ValueTask<List<ProjectJoinRequestView>> Handle(ListProjectJoinRequestsQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Admin, ct);
        return await ViewsAsync(db, await db.ProjectJoinRequestListAsync(project.Id, clock.UtcNow, ct), ct);
    }

    public static async Task<List<ProjectJoinRequestView>> ViewsAsync(IReadSession db, List<ProjectJoinRequestRow> rows, CancellationToken ct)
    {
        var names = await AccessUsers.NamesAsync(db, rows.Select(r => (Guid?)r.UserId), ct);
        return [.. rows.Select(r => names.TryGetValue(r.UserId, out var n) ? new ProjectJoinRequestView(r, n.Name, n.Email) : new ProjectJoinRequestView(r, "", ""))];
    }
}
