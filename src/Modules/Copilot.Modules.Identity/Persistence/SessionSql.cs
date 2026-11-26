using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

/// <summary>Typed SQL for passwords, lockout and browser sessions (Sql/Iam).</summary>
public static partial class SessionSql
{
    [SqlQuery("Iam/GetLoginUser.sql")]
    public static partial Task<LoginUserRow?> GetLoginUserAsync(this IReadSession db, string email, CancellationToken ct);

    [SqlQuery("Iam/RecordLoginFailure.sql")]
    public static partial Task RecordLoginFailureAsync(this IWriteSession db, Guid id, int maxFailures, DateTimeOffset lockedUntil, CancellationToken ct);

    [SqlQuery("Iam/ResetLoginFailures.sql")]
    public static partial Task ResetLoginFailuresAsync(this IWriteSession db, Guid id, CancellationToken ct);

    [SqlQuery("Iam/SetPassword.sql")]
    public static partial Task SetPasswordAsync(this IWriteSession db, Guid id, string passwordHash, CancellationToken ct);

    [SqlQuery("Iam/GetPasswordHash.sql")]
    public static partial Task<string?> GetPasswordHashAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Iam/InsertSession.sql")]
    public static partial Task InsertSessionAsync(this IWriteSession db, Guid id, Guid userId, string tokenHash, string userAgent, DateTimeOffset now, DateTimeOffset expiresAt, CancellationToken ct);

    [SqlQuery("Iam/FindSessionPrincipal.sql")]
    public static partial Task<SessionPrincipalRow?> FindSessionPrincipalAsync(this IReadSession db, string tokenHash, DateTimeOffset now, DateTimeOffset idleSince, CancellationToken ct);

    [SqlQuery("Iam/TouchSession.sql")]
    public static partial Task TouchSessionAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/RevokeSession.sql")]
    public static partial Task<int> RevokeSessionAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/RevokeOtherSessions.sql")]
    public static partial Task<int> RevokeOtherSessionsAsync(this IWriteSession db, Guid userId, Guid keepId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/UpdateProfile.sql")]
    public static partial Task<int> UpdateProfileAsync(this IWriteSession db, Guid id, string name, string language, string timezone, string jobTitle,
        string instructions, Guid? avatarFileId, CancellationToken ct);

    [SqlQuery("Iam/ListUserSessions.sql")]
    public static partial Task<List<UserSessionRow>> ListUserSessionsAsync(this IReadSession db, Guid userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/RevokeUserSession.sql")]
    public static partial Task<int> RevokeUserSessionAsync(this IWriteSession db, Guid id, Guid userId, DateTimeOffset now, CancellationToken ct);
}
