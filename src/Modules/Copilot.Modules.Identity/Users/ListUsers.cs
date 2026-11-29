using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record ListUsersQuery : IQuery<List<UserAdminRow>>;

public sealed class ListUsersQueryHandler(IReadSession db) : IQueryHandler<ListUsersQuery, List<UserAdminRow>>
{
    public async ValueTask<List<UserAdminRow>> Handle(ListUsersQuery q, CancellationToken ct) => await db.ListUsersAsync(ct);
}
