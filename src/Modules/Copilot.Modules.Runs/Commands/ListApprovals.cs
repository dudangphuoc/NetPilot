using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Approval queue of a workspace (Admin Dashboard S-04): pending by default, newest first.</summary>
[RequiresPermission("gov.approve")]
public sealed record ListApprovalsQuery(Guid WorkspaceId, ApprovalStatus? Status = ApprovalStatus.Pending, int Limit = 100) : IQuery<List<ApprovalRow>>;

/// <summary>Handles <see cref="ListApprovalsQuery"/>.</summary>
public sealed class ListApprovalsQueryHandler(IReadSession db) : IQueryHandler<ListApprovalsQuery, List<ApprovalRow>>
{
    public async ValueTask<List<ApprovalRow>> Handle(ListApprovalsQuery q, CancellationToken ct) =>
        await db.ListWorkspaceApprovalsAsync(q.WorkspaceId, q.Status, Math.Clamp(q.Limit, 1, 500), ct);
}
