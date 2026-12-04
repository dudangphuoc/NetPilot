using Copilot.Data;

namespace Copilot.Modules.Tasks.Persistence;

public static partial class ProjectsSql
{
    [SqlQuery("Iam/ProjectInsertWorkspace.sql")]
    public static partial Task ProjectInsertWorkspaceAsync(this IWriteSession db, Guid id, string slug, string name, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectInsert.sql")]
    public static partial Task ProjectInsertAsync(this IWriteSession db, Guid id, Guid workspaceId, string key, string name, string shortDescription,
        string template, Guid createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectGet.sql")]
    public static partial Task<ProjectDetailRow?> ProjectGetAsync(this IReadSession db, Guid projectId, Guid? userId, CancellationToken ct);

    [SqlQuery("Tasks/ProjectGetByWorkspace.sql")]
    public static partial Task<ProjectDetailRow?> ProjectGetByWorkspaceAsync(this IReadSession db, Guid workspaceId, Guid? userId, CancellationToken ct);

    [SqlQuery("Tasks/ProjectListForUser.sql")]
    public static partial Task<List<ProjectListRow>> ProjectListForUserAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/ProjectUpdate.sql")]
    public static partial Task ProjectUpdateAsync(this IWriteSession db, Guid workspaceId, Guid id, string name, string shortDescription, string readme,
        string? defaultRepoOwner, string? defaultRepoName, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectSetClosed.sql")]
    public static partial Task ProjectSetClosedAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset? closedAt, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Iam/ProjectDeleteWorkspace.sql")]
    public static partial Task ProjectDeleteWorkspaceAsync(this IWriteSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectUnpublish.sql")]
    public static partial Task ProjectUnpublishAsync(this IWriteSession db, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/ProjectListMembers.sql")]
    public static partial Task<List<ProjectMemberRoleRow>> ProjectListMembersAsync(this IReadSession db, Guid projectId, CancellationToken ct);

    [SqlQuery("Iam/ProjectListUsers.sql")]
    public static partial Task<List<ProjectUserRow>> ProjectListUsersAsync(this IReadSession db, Guid[] ids, CancellationToken ct);

    [SqlQuery("Tasks/ProjectDeleteMembers.sql")]
    public static partial Task ProjectDeleteMembersAsync(this IWriteSession db, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/ProjectGetMemberRole.sql")]
    public static partial Task<string?> ProjectGetMemberRoleAsync(this IReadSession db, Guid projectId, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/ProjectUpsertMember.sql")]
    public static partial Task ProjectUpsertMemberAsync(this IWriteSession db, Guid projectId, Guid userId, string role, Guid? addedBy, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks/ProjectDeleteMember.sql")]
    public static partial Task ProjectDeleteMemberAsync(this IWriteSession db, Guid projectId, Guid userId, CancellationToken ct);

    [SqlQuery("Iam/ProjectSyncWorkspaceMember.sql")]
    public static partial Task ProjectSyncWorkspaceMemberAsync(this IWriteSession db, Guid workspaceId, Guid userId, string role, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Iam/ProjectRemoveWorkspaceMember.sql")]
    public static partial Task ProjectRemoveWorkspaceMemberAsync(this IWriteSession db, Guid workspaceId, Guid userId, CancellationToken ct);

    [SqlQuery("Iam/ProjectWorkspaceKind.sql")]
    public static partial Task<string?> ProjectWorkspaceKindAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Iam/ProjectFindUserByEmail.sql")]
    public static partial Task<Guid?> ProjectFindUserByEmailAsync(this IReadSession db, string email, CancellationToken ct);
}
