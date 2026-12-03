using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Linking;

public sealed class ReviewStore(IWriteSession db, IClock clock, PrTimeline timeline, PrWorkflow workflow)
{
    public async Task SaveGitHubAsync(Guid workspaceId, PrRow pr, IReadOnlyList<GitHubReview> reviews, CancellationToken ct)
    {
        if (reviews.Count == 0) return;
        var saved = await db.UpsertGitHubReviewsAsync(workspaceId, pr.Id, [.. reviews.Select(_ => Ids.New())], [.. reviews.Select(r => Cut(r.Login, 100))],
            [.. reviews.Select(r => r.Verdict)], [.. reviews.Select(r => Cut(r.Body, 100_000))], [.. reviews.Select(r => r.CommitId)],
            [.. reviews.Select(r => r.Id)], [.. reviews.Select(r => r.SubmittedAt)], clock.UtcNow, ct);
        foreach (var review in reviews.Where(r => saved.Any(s => s.Inserted && s.GithubReviewId == r.Id)))
        {
            await timeline.AppendForPrAsync(workspaceId, pr, PrTimeline.Reviewed,
                PrTimeline.RefOf(pr) with { Verdict = review.Verdict, Source = "github", Author = review.Login },
                $"PR {pr.Owner}/{pr.Name}#{pr.Number} review {review.Verdict} by @{review.Login}", null, review.SubmittedAt, ct);
            await workflow.FireAsync(workspaceId, pr.Id, PrWorkflow.ForVerdict(review.Verdict), ct);
        }
    }

    private static string Cut(string value, int max) => value.Length > max ? value[..max] : value;
}
