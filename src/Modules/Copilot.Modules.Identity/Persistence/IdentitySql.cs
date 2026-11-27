using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

/// <summary>Typed SQL of schema iam (generated from Sql/Iam/*.sql).</summary>
public static partial class IdentitySql
{
    [SqlQuery("Iam/CountUsers.sql")]
    public static partial Task<int> CountUsersAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/InsertUser.sql")]
    public static partial Task InsertUserAsync(this IWriteSession db, Guid id, string email, string name, bool isInstanceAdmin, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/FindUserByEmail.sql")]
    public static partial Task<Guid?> FindUserByEmailAsync(this IReadSession db, string email, CancellationToken ct);

    [SqlQuery("Iam/ListUsers.sql")]
    public static partial Task<List<UserAdminRow>> ListUsersAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/SetUserDevtools.sql")]
    public static partial Task SetUserDevtoolsAsync(this IWriteSession db, Guid id, bool devtools, CancellationToken ct);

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
