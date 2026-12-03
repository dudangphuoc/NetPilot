using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Reviews;

[RequiresPermission("tasks.read")]
public sealed record ListTaskPrReviewsQuery(Guid WorkspaceId, Guid PrId) : IQuery<List<ReviewRow>>;

public sealed class ListTaskPrReviewsQueryHandler(IReadSession db) : IQueryHandler<ListTaskPrReviewsQuery, List<ReviewRow>>
{
    public async ValueTask<List<ReviewRow>> Handle(ListTaskPrReviewsQuery q, CancellationToken ct)
    {
        return await db.ListReviewsAsync(q.WorkspaceId, q.PrId, ct);
    }
}
