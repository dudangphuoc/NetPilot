using Copilot.Cqrs;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectMembersQuery(Guid ProjectId) : IQuery<List<ProjectMemberRow>>;

public sealed class ListProjectMembersQueryHandler(ProjectAccess access) : IQueryHandler<ListProjectMembersQuery, List<ProjectMemberRow>>
{
    public async ValueTask<List<ProjectMemberRow>> Handle(ListProjectMembersQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        return await access.ListMembersAsync(project.Id, ct);
    }
}
