using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.read")]
public sealed record GetTaskReleaseQuery(Guid WorkspaceId, Guid Id) : IQuery<ReleaseRow>;

public sealed class GetTaskReleaseQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<GetTaskReleaseQuery, ReleaseRow>
{
    public async ValueTask<ReleaseRow> Handle(GetTaskReleaseQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return await db.GetReleaseAsync(q.WorkspaceId, q.Id, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
    }
}
