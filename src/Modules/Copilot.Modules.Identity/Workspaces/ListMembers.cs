using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Members of a workspace with their roles.</summary>
[RequiresPermission("workspace.read")]
public sealed record ListMembersQuery(Guid WorkspaceId) : IQuery<List<MemberRow>>;

/// <summary>Handles <see cref="ListMembersQuery"/>.</summary>
public sealed class ListMembersQueryHandler(IReadSession db) : IQueryHandler<ListMembersQuery, List<MemberRow>>
{
    public async ValueTask<List<MemberRow>> Handle(ListMembersQuery q, CancellationToken ct) => await db.ListMembersAsync(q.WorkspaceId, ct);
}
