using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.GitHub.Prs;

[RequiresPermission("tasks.read")]
public sealed record GetTaskPrDetailQuery(Guid WorkspaceId, Guid PrId) : IQuery<TaskPrDetail>;

public sealed class GetTaskPrDetailQueryHandler(IReadSession db, TaskPolicies policies, GitHubClient client, GitHubAccess access)
    : IQueryHandler<GetTaskPrDetailQuery, TaskPrDetail>
{
    public const int MaxDiffBytes = 200 * 1024;

    public async ValueTask<TaskPrDetail> Handle(GetTaskPrDetailQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.GitHub, ct);
        var pr = await db.GetPrAsync(q.WorkspaceId, q.PrId, ct) ?? throw new NotFoundException("TASKS_GITHUB_PR_NOT_FOUND", "No such pull request");
        var repo = await db.GetRepoAsync(q.WorkspaceId, pr.RepoId, ct) ?? throw new NotFoundException("TASKS_GITHUB_REPO_NOT_FOUND", "No such repo");
        var token = await access.RepoTokenAsync(db, q.WorkspaceId, repo, ct);
        var (files, filesTruncated) = await GitHubCall.RunAsync(() => client.FilesAsync(token, pr.Owner, pr.Name, pr.Number, ct));
        var (diff, truncated) = await GitHubCall.RunAsync(() => client.DiffAsync(token, pr.Owner, pr.Name, pr.Number, MaxDiffBytes, ct));
        var reviews = await db.ListReviewsAsync(q.WorkspaceId, pr.Id, ct);
        return new(pr, files, filesTruncated, diff, truncated, reviews);
    }
}
