using Copilot.Data;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Portfolio;

public static partial class PortfolioSql
{
    [SqlQuery("Tasks/PortfolioProjects.sql")]
    public static partial Task<List<PortfolioProjectRow>> PortfolioProjectsAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/PortfolioMembers.sql")]
    public static partial Task<List<PortfolioMembershipRow>> PortfolioMembersAsync(this IReadSession db, Guid userId, Guid[] projectIds, CancellationToken ct);

    [SqlQuery("Tasks/PortfolioMemberRoles.sql")]
    public static partial Task<List<PortfolioRoleRow>> PortfolioMemberRolesAsync(this IReadSession db, Guid callerId, Guid[] projectIds, Guid[] userIds,
        CancellationToken ct);

    [SqlQuery("Tasks/PortfolioItems.sql")]
    public static partial Task<List<PortfolioItemRow>> PortfolioItemsAsync(this IReadSession db, Guid userId, Guid[] projectIds, Guid? assigneeUserId,
        string status, string health, DateTimeOffset? dueBefore, DateTimeOffset? dueAfter, string[] terms, string[] labels, string[] priorities,
        string[] types, bool currentIteration, DateOnly today, CancellationToken ct);

    [SqlQuery("Tasks/MyWorklogs.sql")]
    public static partial Task<List<MyWorklogRow>> MyWorklogsAsync(this IReadSession db, Guid userId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct);

    [SqlQuery("Tasks/MyActivity.sql")]
    public static partial Task<List<MyActivityRow>> MyActivityAsync(this IReadSession db, Guid userId, DateTimeOffset? before, int limit, CancellationToken ct);

    [SqlQuery("Iam/PortfolioUsers.sql")]
    public static partial Task<List<AccessUserRow>> PortfolioUsersAsync(this IReadSession db, Guid[] ids, CancellationToken ct);
}
