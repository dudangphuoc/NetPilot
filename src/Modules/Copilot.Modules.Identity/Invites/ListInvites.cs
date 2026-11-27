using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Invites;

/// <summary>Invite codes of a workspace, newest first (member.manage).</summary>
[RequiresPermission("member.manage")]
public sealed record ListInvitesQuery(Guid WorkspaceId) : IQuery<List<InviteRow>>;

/// <summary>Handles <see cref="ListInvitesQuery"/>.</summary>
public sealed class ListInvitesQueryHandler(IReadSession db) : IQueryHandler<ListInvitesQuery, List<InviteRow>>
{
    public async ValueTask<List<InviteRow>> Handle(ListInvitesQuery q, CancellationToken ct) => await db.ListInvitesAsync(q.WorkspaceId, ct);
}
