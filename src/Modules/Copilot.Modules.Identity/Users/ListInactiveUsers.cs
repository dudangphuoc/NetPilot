using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Security;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record ListInactiveUsersQuery(int Days) : IQuery<List<InactiveUserRow>>;

public sealed class ListInactiveUsersQueryHandler(IReadSession db, IClock clock) : IQueryHandler<ListInactiveUsersQuery, List<InactiveUserRow>>
{
    public async ValueTask<List<InactiveUserRow>> Handle(ListInactiveUsersQuery q, CancellationToken ct)
    {
        if (q.Days is < 0 or > 3650) throw new ValidationException(new Dictionary<string, string> { ["days"] = "Between 0 and 3650" });
        var now = clock.UtcNow;
        return await db.InactiveUsersListAsync(now, now.AddDays(-q.Days), ct);
    }
}
