using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectFieldsQuery(Guid ProjectId) : IQuery<List<ProjectFieldView>>;

public sealed class ListProjectFieldsQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListProjectFieldsQuery, List<ProjectFieldView>>
{
    public async ValueTask<List<ProjectFieldView>> Handle(ListProjectFieldsQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        return await ProjectFieldsReader.ListAsync(db, project, ct);
    }
}
