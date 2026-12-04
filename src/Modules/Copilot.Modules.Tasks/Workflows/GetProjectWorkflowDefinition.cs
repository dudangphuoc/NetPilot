using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Workflows;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectWorkflowDefinitionQuery(Guid ProjectId) : IQuery<WorkflowDefinition>;

public sealed class GetProjectWorkflowDefinitionQueryHandler(IReadSession db, ProjectAccess access)
    : IQueryHandler<GetProjectWorkflowDefinitionQuery, WorkflowDefinition>
{
    public async ValueTask<WorkflowDefinition> Handle(GetProjectWorkflowDefinitionQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        return await WorkflowDefinitionReader.ReadAsync(db, project, ct);
    }
}
