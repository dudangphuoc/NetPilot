using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.read")]
public sealed record GetTaskReleaseQuery(Guid WorkspaceId, Guid Id) : IQuery<ReleaseRow>;

public sealed class GetTaskReleaseQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<GetTaskReleaseQuery, ReleaseRow>
{
    public async ValueTask<ReleaseRow> Handle(GetTaskReleaseQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.History, ct);
        return await db.GetReleaseAsync(q.WorkspaceId, q.Id, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
    }
}
