using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record ListPendingUsersQuery : IQuery<List<UserAdminRow>>;

public sealed class ListPendingUsersQueryHandler(IReadSession db) : IQueryHandler<ListPendingUsersQuery, List<UserAdminRow>>
{
    public async ValueTask<List<UserAdminRow>> Handle(ListPendingUsersQuery q, CancellationToken ct) => await db.PendingUsersListAsync(ct);
}
