using System.Net;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Linking;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Merge;

[RequiresPermission("tasks.merge")]
public sealed record MergeTaskPrCommand(Guid WorkspaceId, Guid PrId, string Method, string ExpectedHeadSha) : ICommand<TaskPrMerged>;

public sealed class MergeTaskPrCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, TaskPolicies policies, UserTokens tokens, GitHubClient client,
    PrTimeline timeline) : ICommandHandler<MergeTaskPrCommand, TaskPrMerged>
{
    public async ValueTask<TaskPrMerged> Handle(MergeTaskPrCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.GitHub, ct);
        var userId = user.RequireUser();
        var pr = await db.LockPrAsync(c.WorkspaceId, c.PrId, ct) ?? throw new NotFoundException("TASKS_GITHUB_PR_NOT_FOUND", "No such pull request");
        var repo = await db.GetRepoAsync(c.WorkspaceId, pr.RepoId, ct) ?? throw new NotFoundException("TASKS_GITHUB_REPO_NOT_FOUND", "No such repo");
        var method = c.Method.Trim().ToLowerInvariant();
        if (!repo.AllowedMethods.Contains(method))
            throw new ValidationException(new Dictionary<string, string> { ["method"] = $"This repo allows: {string.Join(", ", repo.AllowedMethods)}" });
        if (c.ExpectedHeadSha.Trim().Length is < 7 or > 64)
            throw new ValidationException(new Dictionary<string, string> { ["expected_head_sha"] = "The head commit shown when the user clicked merge" });
        var (token, login) = await tokens.RequireAsync(db, userId, ct);
        var live = await GitHubCall.RunAsync(() => client.PullAsync(token, pr.Owner, pr.Name, pr.Number, ct));
        RequireMergeable(live);
        var sha = await MergeAsync(token, pr, method, c.ExpectedHeadSha.Trim(), ct);
        var now = clock.UtcNow;
        await db.InsertMergeAsync(Ids.New(), c.WorkspaceId, pr.Id, method, sha, c.ExpectedHeadSha.Trim(), "site", userId, login, now, ct);
        await db.MarkPrMergedAsync(c.WorkspaceId, pr.Id, now, now, ct);
        var actor = await db.FindPersonByUserAsync(c.WorkspaceId, userId, ct);
        await timeline.AppendForPrAsync(c.WorkspaceId, pr, PrTimeline.Merged, PrTimeline.RefOf(pr) with { Via = "site", Method = method },
            $"PR {pr.Owner}/{pr.Name}#{pr.Number} merged ({method}) from the site by @{login}", actor, now, ct);
        return new(pr.Id, method, sha, login, now);
    }

    private static void RequireMergeable(GitHubPull live)
    {
        if (live.State != "open") throw new PreconditionException("TASKS_GITHUB_PR_CLOSED", $"The pull request is {live.State}");
        if (live.Draft) throw new PreconditionException("TASKS_GITHUB_PR_DRAFT", "A draft pull request cannot be merged");
        if (live.Mergeable == false) throw new PreconditionException("TASKS_GITHUB_PR_NOT_MERGEABLE", "GitHub reports conflicts: the pull request is not mergeable");
    }

    private async Task<string> MergeAsync(string token, PrRow pr, string method, string sha, CancellationToken ct)
    {
        try { return await client.MergeAsync(token, pr.Owner, pr.Name, pr.Number, method, sha, ct); }
        catch (GitHubApiException e) when (e.Status == HttpStatusCode.Conflict || e.GitHubMessage.Contains("Head branch was modified", StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException("TASKS_GITHUB_HEAD_CHANGED", "The pull request head changed since it was shown: reload and review the new commits");
        }
        catch (GitHubApiException e) when (e.Status is HttpStatusCode.MethodNotAllowed or HttpStatusCode.UnprocessableEntity)
        {
            throw new PreconditionException("TASKS_GITHUB_MERGE_REJECTED", $"GitHub refused the merge: {e.GitHubMessage}");
        }
        catch (GitHubApiException e) { throw GitHubCall.Map(e); }
    }
}
