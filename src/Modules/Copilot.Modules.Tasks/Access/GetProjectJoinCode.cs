using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectJoinCodeQuery(Guid ProjectId) : IQuery<string>;

public sealed class GetProjectJoinCodeQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<GetProjectJoinCodeQuery, string>
{
    public async ValueTask<string> Handle(GetProjectJoinCodeQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Owner, ct);
        return await db.ProjectJoinCodeGetAsync(project.Id, ct) ?? "";
    }
}
