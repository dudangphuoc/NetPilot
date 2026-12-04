using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Linking;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Sync;

public sealed class RepoSync(IWriteSession db, IClock clock, GitHubClient client, GitHubAccess access, PrStore prs, ReviewStore reviews)
{
    public const int MaxDetails = 50;

    public async Task<int> SyncAsync(Guid workspaceId, Guid repoId, CancellationToken ct)
    {
        var repo = await db.GetRepoAsync(workspaceId, repoId, ct) ?? throw new NotFoundException("TASKS_GITHUB_REPO_NOT_FOUND", "No such repo");
        var token = await access.RepoTokenAsync(db, workspaceId, repo, ct);
        var poll = await db.GetRepoPollAsync(workspaceId, repoId, ct);
        var (pulls, etag) = poll?.PollCursor is { } since
            ? await GitHubCall.RunAsync(() => client.PullsUpdatedSinceAsync(token, repo.Owner, repo.Name, since, poll.PollEtag, ct))
            : (await OpenAndGoneAsync(workspaceId, repoId, token, repo, ct), null);
        var rows = await prs.UpsertAsync(workspaceId, repoId, pulls ?? [], ct);
        DateTimeOffset?[] seen = [poll?.PollCursor, .. (pulls ?? []).Select(p => (DateTimeOffset?)p.UpdatedAt)];
        await db.SetRepoPollAsync(workspaceId, repoId, etag ?? poll?.PollEtag, seen.Max(), ct);
        await DetailsAsync(workspaceId, repoId, token, [.. rows.Select(r => r.Id)], ct);
        return rows.Count;
    }

    private async Task<List<GitHubPull>> OpenAndGoneAsync(Guid workspaceId, Guid repoId, string token, RepoRow repo, CancellationToken ct)
    {
        var pulls = await GitHubCall.RunAsync(() => client.OpenPullsAsync(token, repo.Owner, repo.Name, ct));
        var open = pulls.Select(p => p.Number).ToHashSet();
        foreach (var gone in (await db.ListOpenPrsAsync(workspaceId, repoId, ct)).Where(p => !open.Contains(p.Number)).Take(MaxDetails))
            pulls.Add(await GitHubCall.RunAsync(() => client.PullAsync(token, repo.Owner, repo.Name, gone.Number, ct)));
        return pulls;
    }

    private async Task DetailsAsync(Guid workspaceId, Guid repoId, string token, HashSet<Guid> changed, CancellationToken ct)
    {
        var open = await db.ListOpenPrsAsync(workspaceId, repoId, ct);
        var linked = (await db.LinkedItemsAsync(workspaceId, [.. open.Select(r => r.Id)], ct)).Select(l => l.PrId).ToHashSet();
        foreach (var row in open.Where(r => linked.Contains(r.Id) && (changed.Contains(r.Id) || !Settled(r))).Take(MaxDetails))
            await DetailAsync(workspaceId, token, row, ct);
    }

    private static bool Settled(PrRow row) => row.Mergeable is not null && row.Checks is "success" or "failure" or "none";

    private async Task DetailAsync(Guid workspaceId, string token, PrRow row, CancellationToken ct)
    {
        var pull = await GitHubCall.RunAsync(() => client.PullAsync(token, row.Owner, row.Name, row.Number, ct));
        var asked = clock.UtcNow;
        var checks = await GitHubCall.RunAsync(() => client.ChecksAsync(token, row.Owner, row.Name, pull.HeadSha, ct));
        await db.UpdatePrDetailAsync(workspaceId, row.Id, pull.HeadSha, pull.Mergeable, checks, asked, clock.UtcNow, ct);
        var found = await GitHubCall.RunAsync(() => client.ReviewsAsync(token, row.Owner, row.Name, row.Number, ct));
        await reviews.SaveGitHubAsync(workspaceId, row, found, ct);
    }
}
