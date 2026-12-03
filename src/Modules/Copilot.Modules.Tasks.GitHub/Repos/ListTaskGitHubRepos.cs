using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Repos;

[RequiresPermission("tasks.read")]
public sealed record ListTaskGitHubReposQuery(Guid WorkspaceId) : IQuery<List<RepoRow>>;

public sealed class ListTaskGitHubReposQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListTaskGitHubReposQuery, List<RepoRow>>
{
    public async ValueTask<List<RepoRow>> Handle(ListTaskGitHubReposQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return await db.ListReposAsync(q.WorkspaceId, ct);
    }
}
