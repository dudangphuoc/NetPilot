using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectInvitesQuery(Guid ProjectId) : IQuery<List<ProjectInviteRow>>;

public sealed class ListProjectInvitesQueryHandler(IReadSession db, IClock clock, ProjectAccess access) : IQueryHandler<ListProjectInvitesQuery, List<ProjectInviteRow>>
{
    public async ValueTask<List<ProjectInviteRow>> Handle(ListProjectInvitesQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Admin, ct);
        return await db.ProjectInviteListAsync(project.Id, clock.UtcNow, ct);
    }
}
