using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.read")]
public sealed record CollectTaskReleaseQuery(Guid WorkspaceId, Guid? ProjectId, DateTimeOffset? From, DateTimeOffset? To) : IQuery<ReleaseCollection>;

public sealed class CollectTaskReleaseQueryHandler(ReleaseCollector collector, ProjectAccess access) : IQueryHandler<CollectTaskReleaseQuery, ReleaseCollection>
{
    public async ValueTask<ReleaseCollection> Handle(CollectTaskReleaseQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return await collector.CollectAsync(q.WorkspaceId, q.ProjectId, q.From, q.To, null, ct);
    }
}
