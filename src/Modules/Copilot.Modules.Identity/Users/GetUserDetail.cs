using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

/// <summary>One user with their workspaces and roles (side panel of Admin Dashboard → Users).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record GetUserDetailQuery(Guid UserId) : IQuery<UserDetail>;

/// <summary>Handles <see cref="GetUserDetailQuery"/>.</summary>
public sealed class GetUserDetailQueryHandler(IReadSession db) : IQueryHandler<GetUserDetailQuery, UserDetail>
{
    public async ValueTask<UserDetail> Handle(GetUserDetailQuery q, CancellationToken ct) =>
        new(await UserAdmin.RequireAsync(db, q.UserId, ct), await db.ListMembershipsAsync(q.UserId, ct));
}
