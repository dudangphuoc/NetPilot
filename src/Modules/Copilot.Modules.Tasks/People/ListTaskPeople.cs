using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.People;

[RequiresPermission("tasks.read")]
public sealed record ListTaskPeopleQuery(Guid WorkspaceId) : IQuery<List<PersonRow>>;

public sealed class ListTaskPeopleQueryHandler(IReadSession db) : IQueryHandler<ListTaskPeopleQuery, List<PersonRow>>
{
    public async ValueTask<List<PersonRow>> Handle(ListTaskPeopleQuery q, CancellationToken ct)
    {
        return await db.ListPeopleAsync(q.WorkspaceId, ct);
    }
}
