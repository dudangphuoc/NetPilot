using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Handover;

[Access(AccessKind.Authenticated)]
public sealed record ListOffboardedPeopleQuery : IQuery<List<OffboardedPersonRow>>;

public sealed class ListOffboardedPeopleQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListOffboardedPeopleQuery, List<OffboardedPersonRow>>
{
    public async ValueTask<List<OffboardedPersonRow>> Handle(ListOffboardedPeopleQuery q, CancellationToken ct)
    {
        var me = user.RequireUser();
        var leavers = await db.OffboardedPeopleListAsync(ct);
        if (leavers.Count == 0) return [];
        var all = user.IsInstanceAdmin && user.KeyWorkspaceId is null;
        var seen = (await db.OffboardedPeopleSeenAsync([.. leavers.Select(p => p.Id)], me, all, ct)).Select(s => s.UserId).ToHashSet();
        return [.. leavers.Where(p => seen.Contains(p.Id))];
    }
}
