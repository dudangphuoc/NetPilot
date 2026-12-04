using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record ListTaskProjectsQuery : IQuery<List<ProjectListRow>>;

public sealed class ListTaskProjectsQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListTaskProjectsQuery, List<ProjectListRow>>
{
    public async ValueTask<List<ProjectListRow>> Handle(ListTaskProjectsQuery q, CancellationToken ct)
    {
        var projects = await db.ProjectListForUserAsync(user.RequireUser(), ct);
        return user.KeyWorkspaceId is { } key ? [.. projects.Where(p => p.WorkspaceId == key)] : projects;
    }
}
