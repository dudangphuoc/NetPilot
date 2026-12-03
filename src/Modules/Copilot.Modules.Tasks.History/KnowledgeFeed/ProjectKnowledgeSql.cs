using Copilot.Data;

namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public static partial class ProjectKnowledgeSql
{
    [SqlQuery("Iam/ProjectKnowledgeWorkspaces.sql")]
    public static partial Task<List<ProjectKnowledgeWorkspaceRow>> ProjectKnowledgeWorkspacesAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks/ProjectKnowledgeProjects.sql")]
    public static partial Task<List<ProjectKnowledgeProjectRow>> ProjectKnowledgeProjectsAsync(this IReadSession db, Guid[] workspaceIds, CancellationToken ct);

    [SqlQuery("Tasks/ProjectKnowledgeItems.sql")]
    public static partial Task<List<ProjectKnowledgeItemRow>> ProjectKnowledgeItemsAsync(this IReadSession db, Guid workspaceId, Guid projectId,
        DateTimeOffset since, Guid sinceId, int limit, CancellationToken ct);

    [SqlQuery("Tasks/ProjectKnowledgeComments.sql")]
    public static partial Task<List<ProjectKnowledgeCommentRow>> ProjectKnowledgeCommentsAsync(this IReadSession db, Guid workspaceId, Guid[] itemIds,
        CancellationToken ct);

    [SqlQuery("Tasks_History/ProjectKnowledgeReleases.sql")]
    public static partial Task<List<ProjectKnowledgeReleaseRow>> ProjectKnowledgeReleasesAsync(this IReadSession db, Guid workspaceId, Guid projectId,
        DateTimeOffset since, Guid sinceId, int limit, CancellationToken ct);
}
