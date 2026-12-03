using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Ai;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectAiQuery(Guid ProjectId) : IQuery<ProjectAiRow>;

public sealed class GetProjectAiQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<GetProjectAiQuery, ProjectAiRow>
{
    public async ValueTask<ProjectAiRow> Handle(GetProjectAiQuery q, CancellationToken ct)
    {
        var p = await access.RequireAsync(q.ProjectId, ProjectRole.Admin, ct);
        return await db.ProjectAiGetAsync(p.WorkspaceId, p.Id, ct) ?? throw ProjectAccess.NotFound();
    }
}
