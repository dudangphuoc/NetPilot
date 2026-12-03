using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Public;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectPublishQuery(Guid ProjectId) : IQuery<ProjectPublishState>;

public sealed class GetProjectPublishQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<GetProjectPublishQuery, ProjectPublishState>
{
    public async ValueTask<ProjectPublishState> Handle(GetProjectPublishQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Admin, ct);
        return ProjectPublishState.From(await db.PublicPublishSettingsAsync(project.Id, ct));
    }
}
