using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

[RequiresPermission("tasks.read")]
public sealed record ListTaskQualityQuery(Guid WorkspaceId, Guid? PersonId, DateOnly? FromMonth, DateOnly? ToMonth) : IQuery<TaskQualityList>;

public sealed class ListTaskQualityQueryHandler(QualityReader reader) : IQueryHandler<ListTaskQualityQuery, TaskQualityList>
{
    public async ValueTask<TaskQualityList> Handle(ListTaskQualityQuery q, CancellationToken ct)
    {
        return await reader.ReadAsync(q.WorkspaceId, q.PersonId, q.FromMonth, q.ToMonth, ct);
    }
}
