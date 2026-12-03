using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Workflows;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectWorkflowsQuery(Guid ProjectId) : IQuery<List<ProjectWorkflow>>;

public sealed class ListProjectWorkflowsQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListProjectWorkflowsQuery, List<ProjectWorkflow>>
{
    public async ValueTask<List<ProjectWorkflow>> Handle(ListProjectWorkflowsQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        return await db.WorkflowListAsync(project.WorkspaceId, project.Id, ct);
    }
}
