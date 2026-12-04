using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record ListMyInvitesQuery : IQuery<List<ProjectInviteRow>>;

public sealed class ListMyInvitesQueryHandler(IReadSession db, ICurrentUser user, IClock clock) : IQueryHandler<ListMyInvitesQuery, List<ProjectInviteRow>>
{
    public async ValueTask<List<ProjectInviteRow>> Handle(ListMyInvitesQuery q, CancellationToken ct)
    {
        var account = await db.ProjectInviteUserAsync(user.RequireUser(), ct);
        return account is null ? [] : await db.ProjectInviteListMineAsync(account.Email.Trim(), clock.UtcNow, ct);
    }
}
