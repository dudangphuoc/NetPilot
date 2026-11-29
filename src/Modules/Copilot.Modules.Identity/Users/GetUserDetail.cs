using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record GetUserDetailQuery(Guid UserId) : IQuery<UserDetail>;

public sealed class GetUserDetailQueryHandler(IReadSession db) : IQueryHandler<GetUserDetailQuery, UserDetail>
{
    public async ValueTask<UserDetail> Handle(GetUserDetailQuery q, CancellationToken ct) =>
        new(await UserAdmin.RequireAsync(db, q.UserId, ct), await db.ListMembershipsAsync(q.UserId, ct));
}
