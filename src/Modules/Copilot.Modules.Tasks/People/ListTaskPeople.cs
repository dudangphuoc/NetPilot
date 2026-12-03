using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.People;

[RequiresPermission("tasks.read")]
public sealed record ListTaskPeopleQuery(Guid WorkspaceId) : IQuery<List<PersonRow>>;

public sealed class ListTaskPeopleQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskPeopleQuery, List<PersonRow>>
{
    public async ValueTask<List<PersonRow>> Handle(ListTaskPeopleQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Core, ct);
        return await db.ListPeopleAsync(q.WorkspaceId, ct);
    }
}
