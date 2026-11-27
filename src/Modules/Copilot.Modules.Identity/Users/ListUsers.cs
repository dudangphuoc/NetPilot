using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

/// <summary>Every user of the instance, newest first (Admin Dashboard → Users, instance admins).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record ListUsersQuery : IQuery<List<UserAdminRow>>;

/// <summary>Handles <see cref="ListUsersQuery"/>.</summary>
public sealed class ListUsersQueryHandler(IReadSession db) : IQueryHandler<ListUsersQuery, List<UserAdminRow>>
{
    public async ValueTask<List<UserAdminRow>> Handle(ListUsersQuery q, CancellationToken ct) => await db.ListUsersAsync(ct);
}
