using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Governance.Persistence;

namespace Copilot.Modules.Governance.Commands;

/// <summary>Latest audit entries of a workspace (newest first).</summary>
[RequiresPermission("gov.write")]
public sealed record ListAuditQuery(Guid WorkspaceId, int Limit = 100) : IQuery<List<AuditRow>>;

/// <summary>Handles <see cref="ListAuditQuery"/>.</summary>
public sealed class ListAuditQueryHandler(IReadSession db) : IQueryHandler<ListAuditQuery, List<AuditRow>>
{
    public async ValueTask<List<AuditRow>> Handle(ListAuditQuery q, CancellationToken ct) => await db.ListAuditAsync(q.WorkspaceId, Math.Clamp(q.Limit, 1, 500), ct);
}
