using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Views;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectViewsQuery(Guid ProjectId) : IQuery<List<ProjectView>>;

public sealed class ListProjectViewsQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListProjectViewsQuery, List<ProjectView>>
{
    public async ValueTask<List<ProjectView>> Handle(ListProjectViewsQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        return [.. (await db.ViewListAsync(project.WorkspaceId, project.Id, ct)).Select(ProjectView.From)];
    }
}
