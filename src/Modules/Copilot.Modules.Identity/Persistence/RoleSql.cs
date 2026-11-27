using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

/// <summary>Typed SQL for roles, the permission matrix and memberships (Sql/Iam).</summary>
public static partial class RoleSql
{
    [SqlQuery("Iam/ListRoles.sql")]
    public static partial Task<List<RoleRow>> ListRolesAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/ListRolePermissions.sql")]
    public static partial Task<List<RolePermissionRow>> ListRolePermissionsAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/GrantRolePermission.sql")]
    public static partial Task GrantRolePermissionAsync(this IWriteSession db, string role, string permission, CancellationToken ct);

    [SqlQuery("Iam/RevokeRolePermission.sql")]
    public static partial Task RevokeRolePermissionAsync(this IWriteSession db, string role, string permission, CancellationToken ct);

    [SqlQuery("Iam/InsertRole.sql")]
    public static partial Task InsertRoleAsync(this IWriteSession db, string name, string label, int position, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/DeleteRole.sql")]
    public static partial Task<int> DeleteRoleAsync(this IWriteSession db, string name, CancellationToken ct);

    [SqlQuery("Iam/RemoveMember.sql")]
    public static partial Task RemoveMemberAsync(this IWriteSession db, Guid workspaceId, Guid userId, CancellationToken ct);

    [SqlQuery("Iam/CountOwners.sql")]
    public static partial Task<int> CountOwnersAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);
}
