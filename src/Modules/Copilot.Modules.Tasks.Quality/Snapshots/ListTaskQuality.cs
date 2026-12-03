using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

[RequiresPermission("tasks.read")]
public sealed record ListTaskQualityQuery(Guid WorkspaceId, Guid? PersonId, DateOnly? FromMonth, DateOnly? ToMonth) : IQuery<TaskQualityList>;

public sealed class ListTaskQualityQueryHandler(QualityReader reader, TaskPolicies policies) : IQueryHandler<ListTaskQualityQuery, TaskQualityList>
{
    public async ValueTask<TaskQualityList> Handle(ListTaskQualityQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Quality, ct);
        return await reader.ReadAsync(q.WorkspaceId, q.PersonId, q.FromMonth, q.ToMonth, ct);
    }
}
