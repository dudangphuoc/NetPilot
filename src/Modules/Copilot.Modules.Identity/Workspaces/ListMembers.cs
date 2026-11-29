using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

[RequiresPermission("workspace.read")]
public sealed record ListMembersQuery(Guid WorkspaceId) : IQuery<List<MemberRow>>;

public sealed class ListMembersQueryHandler(IReadSession db) : IQueryHandler<ListMembersQuery, List<MemberRow>>
{
    public async ValueTask<List<MemberRow>> Handle(ListMembersQuery q, CancellationToken ct) => await db.ListMembersAsync(q.WorkspaceId, ct);
}
