using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

public static partial class UserStatusSql
{
    [SqlQuery("Iam/UserStatusGet.sql")]
    public static partial Task<string?> UserStatusGetAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Iam/UserStatusSet.sql")]
    public static partial Task UserStatusSetAsync(this IWriteSession db, Guid id, string status, DateTimeOffset now, Guid? changedBy, CancellationToken ct);

    [SqlQuery("Iam/PendingUsersList.sql")]
    public static partial Task<List<UserAdminRow>> PendingUsersListAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/SetIntegrationsAdmin.sql")]
    public static partial Task SetIntegrationsAdminAsync(this IWriteSession db, Guid id, bool value, CancellationToken ct);
}
