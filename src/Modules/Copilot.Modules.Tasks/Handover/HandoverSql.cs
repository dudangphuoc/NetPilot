using Copilot.Data;

namespace Copilot.Modules.Tasks.Handover;

public static partial class HandoverSql
{
    [SqlQuery("Tasks/HandoverMemberProjects.sql")]
    public static partial Task<List<HandoverProjectRow>> HandoverMemberProjectsAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/HandoverAdminProjects.sql")]
    public static partial Task<List<HandoverProjectRow>> HandoverAdminProjectsAsync(this IReadSession db, Guid userId, bool all, CancellationToken ct);

    [SqlQuery("Tasks/HandoverOpenItems.sql")]
    public static partial Task<List<HandoverItemRow>> HandoverOpenItemsAsync(this IReadSession db, Guid workspaceId, Guid projectId, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/HandoverCloseOpenAccess.sql")]
    public static partial Task HandoverCloseOpenAccessAsync(this IWriteSession db, Guid userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/OrphanedWorkList.sql")]
    public static partial Task<List<OrphanedWorkRow>> OrphanedWorkListAsync(this IReadSession db, Guid[] projectIds, Guid[] userIds, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/OffboardedPeopleSeen.sql")]
    public static partial Task<List<OffboardedSeenRow>> OffboardedPeopleSeenAsync(this IReadSession db, Guid[] userIds, Guid caller, bool all, CancellationToken ct);

    [SqlQuery("Iam/OffboardedPeopleList.sql")]
    public static partial Task<List<OffboardedPersonRow>> OffboardedPeopleListAsync(this IReadSession db, CancellationToken ct);
}
