using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Policies;

[RequiresPermission("tasks.read")]
public sealed record ListTaskPoliciesQuery(Guid WorkspaceId) : IQuery<List<FeaturePolicyRow>>;

public sealed class ListTaskPoliciesQueryHandler(IReadSession db) : IQueryHandler<ListTaskPoliciesQuery, List<FeaturePolicyRow>>
{
    public async ValueTask<List<FeaturePolicyRow>> Handle(ListTaskPoliciesQuery q, CancellationToken ct)
    {
        var stored = (await db.ListPoliciesAsync(q.WorkspaceId, ct)).ToDictionary(p => p.Feature, StringComparer.Ordinal);
        return [.. TaskFeatures.All.Select(f => stored.GetValueOrDefault(f) ?? new FeaturePolicyRow(f, false, "{}", null, DateTimeOffset.MinValue))];
    }
}
