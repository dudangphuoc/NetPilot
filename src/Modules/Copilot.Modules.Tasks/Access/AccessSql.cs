using Copilot.Data;

namespace Copilot.Modules.Tasks.Access;

public static partial class AccessSql
{
    [SqlQuery("Tasks/ProjectInviteInsert.sql")]
    public static partial Task ProjectInviteInsertAsync(this IWriteSession db, Guid id, Guid projectId, string name, string email, string role, string tokenHash,
        Guid createdBy, DateTimeOffset now, DateTimeOffset expiresAt, CancellationToken ct);

    [SqlQuery("Tasks/ProjectInviteList.sql")]
    public static partial Task<List<ProjectInviteRow>> ProjectInviteListAsync(this IReadSession db, Guid projectId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectInviteListMine.sql")]
    public static partial Task<List<ProjectInviteRow>> ProjectInviteListMineAsync(this IReadSession db, string email, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectInviteByToken.sql")]
    public static partial Task<ProjectInviteRow?> ProjectInviteByTokenAsync(this IReadSession db, string tokenHash, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectInviteAccept.sql")]
    public static partial Task ProjectInviteAcceptAsync(this IWriteSession db, Guid id, Guid userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectInviteRevoke.sql")]
    public static partial Task<string?> ProjectInviteRevokeAsync(this IWriteSession db, Guid id, Guid projectId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectInviteRevokeOpen.sql")]
    public static partial Task ProjectInviteRevokeOpenAsync(this IWriteSession db, Guid projectId, string email, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinCodeSet.sql")]
    public static partial Task ProjectJoinCodeSetAsync(this IWriteSession db, Guid projectId, string? joinCode, CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinTarget.sql")]
    public static partial Task<Guid?> ProjectJoinTargetAsync(this IReadSession db, string joinCode, CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinRequestInsert.sql")]
    public static partial Task ProjectJoinRequestInsertAsync(this IWriteSession db, Guid id, Guid projectId, Guid userId, string role, string message,
        DateTimeOffset now, DateTimeOffset expiresAt, CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinRequestExpireOpen.sql")]
    public static partial Task ProjectJoinRequestExpireOpenAsync(this IWriteSession db, Guid projectId, Guid userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinRequestOpenExists.sql")]
    public static partial Task<bool> ProjectJoinRequestOpenExistsAsync(this IReadSession db, Guid projectId, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinRequestList.sql")]
    public static partial Task<List<ProjectJoinRequestRow>> ProjectJoinRequestListAsync(this IReadSession db, Guid projectId, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinRequestListMine.sql")]
    public static partial Task<List<ProjectJoinRequestRow>> ProjectJoinRequestListMineAsync(this IReadSession db, Guid userId, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinRequestGet.sql")]
    public static partial Task<ProjectJoinRequestRow?> ProjectJoinRequestGetAsync(this IReadSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectJoinRequestDecide.sql")]
    public static partial Task<bool> ProjectJoinRequestDecideAsync(this IWriteSession db, Guid id, Guid? decidedBy, string decision, string role,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectAuditInsert.sql")]
    public static partial Task ProjectAuditInsertAsync(this IWriteSession db, Guid id, Guid projectId, Guid? actorId, Guid? targetUserId, string? targetEmail,
        string action, string? role, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ProjectAuditList.sql")]
    public static partial Task<List<ProjectAuditRow>> ProjectAuditListAsync(this IReadSession db, Guid projectId, int limit, CancellationToken ct);

    [SqlQuery("Iam/ProjectInviteUser.sql")]
    public static partial Task<AccessUserRow?> ProjectInviteUserAsync(this IReadSession db, Guid id, CancellationToken ct);
}
