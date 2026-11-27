using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.RoleMatrixAdmin;

/// <summary>The role catalogue and matrix (any signed-in user: role pickers and the Admin Dashboard menu need
/// it).</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetRoleMatrixQuery : IQuery<RoleMatrixView>;

/// <summary>Handles <see cref="GetRoleMatrixQuery"/>.</summary>
public sealed class GetRoleMatrixQueryHandler(IReadSession db, RoleMatrix matrix) : IQueryHandler<GetRoleMatrixQuery, RoleMatrixView>
{
    public async ValueTask<RoleMatrixView> Handle(GetRoleMatrixQuery q, CancellationToken ct) =>
        new(await db.ListRolesAsync(ct), await matrix.ExpandedAsync(ct), Permissions.Catalog);
}
