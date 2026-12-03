using System.Net;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Linking;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Merge;

[RequiresPermission("tasks.merge")]
public sealed record MergeTaskPrCommand(Guid WorkspaceId, Guid PrId, string Method, string ExpectedHeadSha) : ICommand<TaskPrMerged>;

public sealed class MergeTaskPrCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, GitHubAccess access, GitHubClient client,
    PrTimeline timeline, PrWorkflow workflow, ProjectAccess project) : ICommandHandler<MergeTaskPrCommand, TaskPrMerged>
{
    public static readonly TimeSpan IntentLifetime = TimeSpan.FromMinutes(5);

    public async ValueTask<TaskPrMerged> Handle(MergeTaskPrCommand c, CancellationToken ct)
    {
        await project.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var userId = user.RequireUser();
        var pr = await db.GetPrAsync(c.WorkspaceId, c.PrId, ct) ?? throw new NotFoundException("TASKS_GITHUB_PR_NOT_FOUND", "No such pull request");
        var repo = await db.GetRepoAsync(c.WorkspaceId, pr.RepoId, ct) ?? throw new NotFoundException("TASKS_GITHUB_REPO_NOT_FOUND", "No such repo");
        var (method, expected) = (c.Method.Trim().ToLowerInvariant(), c.ExpectedHeadSha.Trim());
        if (!repo.AllowedMethods.Contains(method))
            throw new ValidationException(new Dictionary<string, string> { ["method"] = $"This repo allows: {string.Join(", ", repo.AllowedMethods)}" });
        if (expected.Length is < 7 or > 64)
            throw new ValidationException(new Dictionary<string, string> { ["expected_head_sha"] = "The head commit shown when the user clicked merge" });
        var (token, login) = await access.ActorTokenAsync(db, c.WorkspaceId, userId, ct);
        RequireMergeable(await GitHubCall.RunAsync(() => client.PullAsync(token, pr.Owner, pr.Name, pr.Number, ct)));
        var intent = await ClaimAsync(c.WorkspaceId, pr.Id, method, expected, userId, login, ct);
        var sha = await MergeAsync(token, pr, method, expected, c.WorkspaceId, intent, ct);
        var now = clock.UtcNow;
        if (await db.CompleteMergeAsync(c.WorkspaceId, intent, sha, now, ct) == 1)
        {
            await db.MarkPrMergedAsync(c.WorkspaceId, pr.Id, now, now, ct);
            await timeline.MergedAsync(c.WorkspaceId, pr, new MergeRecordRow("site", method, userId, login), now, ct);
            await workflow.FireAsync(c.WorkspaceId, pr.Id, PrWorkflow.PrMerged, ct);
        }
        else if (sha.Length > 0) await db.FillMergeShaAsync(c.WorkspaceId, intent, sha, ct);
        return new(pr.Id, method, sha, login, now);
    }

    private async Task<Guid> ClaimAsync(Guid workspaceId, Guid prId, string method, string expected, Guid userId, string login, CancellationToken ct)
    {
        var id = Ids.New();
        var now = clock.UtcNow;
        if (await db.InsertMergeIntentAsync(id, workspaceId, prId, method, expected, userId, login, now, now - IntentLifetime, ct) == 0)
            throw new ConflictException("TASKS_GITHUB_MERGE_RUNNING", "This pull request is already merged or another merge of it is running");
        await db.ReleaseAsync(ct);
        return id;
    }

    private static void RequireMergeable(GitHubPull live)
    {
        if (live.State != "open") throw new PreconditionException("TASKS_GITHUB_PR_CLOSED", $"The pull request is {live.State}");
        if (live.Draft) throw new PreconditionException("TASKS_GITHUB_PR_DRAFT", "A draft pull request cannot be merged");
        if (live.Mergeable == false) throw new PreconditionException("TASKS_GITHUB_PR_NOT_MERGEABLE", "GitHub reports conflicts: the pull request is not mergeable");
    }

    private async Task<string> MergeAsync(string token, PrRow pr, string method, string sha, Guid workspaceId, Guid intent, CancellationToken ct)
    {
        try { return await client.MergeAsync(token, pr.Owner, pr.Name, pr.Number, method, sha, ct); }
        catch (GitHubApiException e) when ((int)e.Status is >= 400 and < 500)
        {
            await db.DropMergeIntentAsync(workspaceId, intent, CancellationToken.None);
            await db.CommitAsync(CancellationToken.None);
            throw Refused(e);
        }
        catch (GitHubApiException e) { throw Unconfirmed($"GitHub answered {(int)e.Status}: {e.GitHubMessage}"); }
        catch (HttpRequestException e) { throw Unconfirmed(e.Message); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { throw Unconfirmed("the call timed out"); }
    }

    private static AppException Refused(GitHubApiException e)
    {
        if (e.Status == HttpStatusCode.Conflict || e.GitHubMessage.Contains("Head branch was modified", StringComparison.OrdinalIgnoreCase))
            return new ConflictException("TASKS_GITHUB_HEAD_CHANGED", "The pull request head changed since it was shown: reload and review the new commits");
        if (e.Status is HttpStatusCode.MethodNotAllowed or HttpStatusCode.UnprocessableEntity)
            return new PreconditionException("TASKS_GITHUB_MERGE_REJECTED", $"GitHub refused the merge: {e.GitHubMessage}");
        return GitHubCall.Map(e);
    }

    private static UnavailableException Unconfirmed(string why) =>
        new("TASKS_GITHUB_MERGE_UNCONFIRMED", $"GitHub did not confirm the merge ({why}); the pull request stays claimed for "
            + $"{IntentLifetime.TotalMinutes:0} minutes until GitHub reports whether it merged");
}
