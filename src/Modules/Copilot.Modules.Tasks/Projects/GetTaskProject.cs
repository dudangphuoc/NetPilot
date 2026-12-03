using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record GetTaskProjectQuery(Guid ProjectId) : IQuery<ProjectDetailRow>;

public sealed class GetTaskProjectQueryHandler(ProjectAccess access) : IQueryHandler<GetTaskProjectQuery, ProjectDetailRow>
{
    public async ValueTask<ProjectDetailRow> Handle(GetTaskProjectQuery q, CancellationToken ct) => await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
}
