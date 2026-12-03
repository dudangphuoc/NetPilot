using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Linking;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Reviews;

[RequiresPermission("tasks.write")]
public sealed record SubmitTaskPrReviewCommand(Guid WorkspaceId, Guid PrId, string Verdict, string Body, string Findings, bool PostToGitHub, string Client)
    : ICommand<ReviewRow>;

public sealed class SubmitTaskPrReviewCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, GitHubAccess access,
    GitHubClient client, PrTimeline timeline, PrWorkflow workflow, ProjectAccess project) : ICommandHandler<SubmitTaskPrReviewCommand, ReviewRow>
{
    public async ValueTask<ReviewRow> Handle(SubmitTaskPrReviewCommand c, CancellationToken ct)
    {
        await project.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var userId = user.RequireUser();
        var (verdict, body, findings, author) = ReviewInput.Normalize(c.Verdict, c.Body, c.Findings, c.Client);
        var pr = await db.GetPrAsync(c.WorkspaceId, c.PrId, ct) ?? throw new NotFoundException("TASKS_GITHUB_PR_NOT_FOUND", "No such pull request");
        long? posted = null;
        if (c.PostToGitHub)
        {
            var (token, _) = await access.ActorTokenAsync(db, c.WorkspaceId, userId, ct);
            var githubId = await GitHubCall.RunAsync(() => client.PostReviewAsync(token, pr.Owner, pr.Name, pr.Number, pr.HeadSha, verdict, body, ct));
            posted = githubId > 0 ? githubId : null;
        }
        var id = Ids.New();
        var now = clock.UtcNow;
        await db.InsertSiteReviewAsync(id, c.WorkspaceId, pr.Id, author, userId, verdict, body, findings, pr.HeadSha, posted, now, ct);
        var actor = await db.FindPersonByUserAsync(c.WorkspaceId, userId, ct);
        await timeline.AppendForPrAsync(c.WorkspaceId, pr, PrTimeline.Reviewed, PrTimeline.RefOf(pr) with { Verdict = verdict, Source = "site", Author = author },
            $"PR {pr.Owner}/{pr.Name}#{pr.Number} review {verdict} by {author}", actor, now, ct);
        await workflow.FireAsync(c.WorkspaceId, pr.Id, PrWorkflow.ForVerdict(verdict), ct);
        return (await db.ListReviewsAsync(c.WorkspaceId, pr.Id, ct)).First(r => r.Id == id || (posted is { } g && r.GithubReviewId == g));
    }
}
