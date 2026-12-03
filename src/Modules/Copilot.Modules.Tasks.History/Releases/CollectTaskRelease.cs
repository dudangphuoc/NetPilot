using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.read")]
public sealed record CollectTaskReleaseQuery(Guid WorkspaceId, Guid? ProjectId, DateTimeOffset? From, DateTimeOffset? To) : IQuery<ReleaseCollection>;

public sealed class CollectTaskReleaseQueryHandler(ReleaseCollector collector, TaskPolicies policies) : IQueryHandler<CollectTaskReleaseQuery, ReleaseCollection>
{
    public async ValueTask<ReleaseCollection> Handle(CollectTaskReleaseQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.History, ct);
        return await collector.CollectAsync(q.WorkspaceId, q.ProjectId, q.From, q.To, null, ct);
    }
}
