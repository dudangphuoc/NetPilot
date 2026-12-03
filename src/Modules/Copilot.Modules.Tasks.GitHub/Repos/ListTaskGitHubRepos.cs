using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.GitHub.Repos;

[RequiresPermission("tasks.read")]
public sealed record ListTaskGitHubReposQuery(Guid WorkspaceId) : IQuery<List<RepoRow>>;

public sealed class ListTaskGitHubReposQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskGitHubReposQuery, List<RepoRow>>
{
    public async ValueTask<List<RepoRow>> Handle(ListTaskGitHubReposQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.GitHub, ct);
        return await db.ListReposAsync(q.WorkspaceId, ct);
    }
}
