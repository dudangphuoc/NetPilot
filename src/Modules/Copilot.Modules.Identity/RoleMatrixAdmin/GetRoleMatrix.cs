using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.RoleMatrixAdmin;

[Access(AccessKind.Authenticated)]
public sealed record GetRoleMatrixQuery : IQuery<RoleMatrixView>;

public sealed class GetRoleMatrixQueryHandler(IReadSession db, RoleMatrix matrix) : IQueryHandler<GetRoleMatrixQuery, RoleMatrixView>
{
    public async ValueTask<RoleMatrixView> Handle(GetRoleMatrixQuery q, CancellationToken ct) =>
        new(await db.ListRolesAsync(ct), await matrix.ExpandedAsync(ct), Permissions.Catalog);
}
