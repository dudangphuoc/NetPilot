using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

/// <summary>Typed SQL of schema iam (generated from Sql/Iam/*.sql).</summary>
public static partial class IdentitySql
{
    [SqlQuery("Iam/CountUsers.sql")]
    public static partial Task<int> CountUsersAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/InsertUser.sql")]
    public static partial Task InsertUserAsync(this IWriteSession db, Guid id, string email, string name, bool isInstanceAdmin, DateTimeOffset now,
        DateTimeOffset? emailVerifiedAt, CancellationToken ct);

    [SqlQuery("Iam/FindUserByEmail.sql")]
    public static partial Task<Guid?> FindUserByEmailAsync(this IReadSession db, string email, CancellationToken ct);

    [SqlQuery("Iam/ListUsers.sql")]
    public static partial Task<List<UserAdminRow>> ListUsersAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/SetUserAdminDashboard.sql")]
    public static partial Task SetUserAdminDashboardAsync(this IWriteSession db, Guid id, bool adminDashboard, CancellationToken ct);

    [SqlQuery("Iam/GetUserAdmin.sql")]
    public static partial Task<UserAdminRow?> GetUserAdminAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Iam/UpdateUserAdmin.sql")]
    public static partial Task UpdateUserAdminAsync(this IWriteSession db, Guid id, string name, string email, bool isInstanceAdmin, bool adminDashboard, CancellationToken ct);

    [SqlQuery("Iam/SetUserDisabled.sql")]
    public static partial Task SetUserDisabledAsync(this IWriteSession db, Guid id, DateTimeOffset? disabledAt, CancellationToken ct);

    [SqlQuery("Iam/RevokeUserAccess.sql")]
    public static partial Task RevokeUserAccessAsync(this IWriteSession db, Guid userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/DeleteUser.sql")]
    public static partial Task DeleteUserAsync(this IWriteSession db, Guid id, CancellationToken ct);

    [SqlQuery("Iam/ListWorkspacesAdmin.sql")]
    public static partial Task<List<WorkspaceAdminRow>> ListWorkspacesAdminAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/UpdateWorkspace.sql")]
    public static partial Task UpdateWorkspaceAsync(this IWriteSession db, Guid workspaceId, string slug, string name, CancellationToken ct);

    [SqlQuery("Iam/DeleteWorkspace.sql")]
    public static partial Task DeleteWorkspaceAsync(this IWriteSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/GetUser.sql")]
    public static partial Task<UserRow?> GetUserAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Iam/InsertWorkspace.sql")]
    public static partial Task InsertWorkspaceAsync(this IWriteSession db, Guid id, string slug, string name, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/WorkspaceSlugTaken.sql")]
    public static partial Task<bool> WorkspaceSlugTakenAsync(this IReadSession db, string slug, CancellationToken ct);

    [SqlQuery("Iam/UpsertMember.sql")]
    public static partial Task UpsertMemberAsync(this IWriteSession db, Guid workspaceId, Guid userId, string role, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/GetMemberRole.sql")]
    public static partial Task<string?> GetMemberRoleAsync(this IReadSession db, Guid workspaceId, Guid userId, CancellationToken ct);

    [SqlQuery("Iam/ListMembers.sql")]
    public static partial Task<List<MemberRow>> ListMembersAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Iam/ListMemberships.sql")]
    public static partial Task<List<MembershipRow>> ListMembershipsAsync(this IReadSession db, Guid userId, CancellationToken ct);
}
