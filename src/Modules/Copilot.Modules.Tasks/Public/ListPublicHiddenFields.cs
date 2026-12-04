using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Public;

[Access(AccessKind.Authenticated)]
public sealed record ListPublicHiddenFieldsQuery(Guid ProjectId) : IQuery<List<Guid>>;

public sealed class ListPublicHiddenFieldsQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListPublicHiddenFieldsQuery, List<Guid>>
{
    public async ValueTask<List<Guid>> Handle(ListPublicHiddenFieldsQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Admin, ct);
        return [.. (await db.PublicHiddenFieldsAsync(project.WorkspaceId, project.Id, ct)).Select(r => r.Id)];
    }
}
