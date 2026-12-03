using Copilot.Data;

namespace Copilot.Modules.Identity.Users;

public static partial class OffboardSql
{
    [SqlQuery("Tasks/OffboardOwnedProjects.sql")]
    public static partial Task<List<OffboardOwnedProjectRow>> OffboardOwnedProjectsAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Iam/OffboardRecipient.sql")]
    public static partial Task<bool> OffboardRecipientAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Iam/InactiveUsersList.sql")]
    public static partial Task<List<InactiveUserRow>> InactiveUsersListAsync(this IReadSession db, DateTimeOffset now, DateTimeOffset cutoff, CancellationToken ct);
}
