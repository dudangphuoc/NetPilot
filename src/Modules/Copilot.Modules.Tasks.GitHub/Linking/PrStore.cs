using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Linking;

public sealed class PrStore(IWriteSession db, IClock clock, PrTimeline timeline)
{
    public async Task<List<PrRow>> UpsertAsync(Guid workspaceId, Guid repoId, IReadOnlyList<GitHubPull> pulls, CancellationToken ct)
    {
        if (pulls.Count == 0) return [];
        await db.UpsertPullRequestsAsync(workspaceId, repoId, [.. pulls.Select(_ => Ids.New())], [.. pulls.Select(p => p.Number)], [.. pulls.Select(p => Cut(p.Title, 500))],
            [.. pulls.Select(p => Cut(p.Body, 100_000))], [.. pulls.Select(p => p.HeadRef)], [.. pulls.Select(p => p.BaseRef)], [.. pulls.Select(p => p.HeadSha)],
            [.. pulls.Select(p => p.State)], [.. pulls.Select(p => p.Draft)], [.. pulls.Select(p => p.Mergeable)], [.. pulls.Select(p => p.AuthorLogin)],
            [.. pulls.Select(p => p.Url)], [.. pulls.Select(p => p.UpdatedAt)], [.. pulls.Select(p => p.MergedAt)], [.. pulls.Select(p => p.ClosedAt)],
            clock.UtcNow, ct);
        var rows = await db.ListPrsByNumbersAsync(workspaceId, repoId, [.. pulls.Select(p => p.Number)], ct);
        await LinkAsync(workspaceId, rows, ct);
        foreach (var pull in pulls.Where(p => p is { State: "merged", MergedAt: not null }))
            if (rows.FirstOrDefault(r => r.Number == pull.Number) is { } row) await RecordGitHubMergeAsync(workspaceId, row, pull, ct);
        return rows;
    }

    private async Task LinkAsync(Guid workspaceId, List<PrRow> rows, CancellationToken ct)
    {
        var keysByPr = rows.ToDictionary(r => r.Id, r => PrKeys.Extract(r.Title, r.HeadRef, r.Body));
        string[] keys = [.. keysByPr.Values.SelectMany(k => k).Distinct()];
        if (keys.Length == 0) return;
        var items = (await db.FindItemsByKeysAsync(workspaceId, keys, ct)).ToDictionary(i => i.Key, StringComparer.Ordinal);
        var pairs = keysByPr.SelectMany(p => p.Value.Where(items.ContainsKey).Select(k => (Item: items[k].Id, Pr: p.Key))).Distinct().ToList();
        if (pairs.Count == 0) return;
        var now = clock.UtcNow;
        var added = await db.LinkAutoAsync(workspaceId, [.. pairs.Select(p => p.Item)], [.. pairs.Select(p => p.Pr)], now, ct);
        var byId = rows.ToDictionary(r => r.Id);
        await timeline.AppendAsync(workspaceId, [.. added.Select(a => new TimelineEntry(a.ItemId, PrTimeline.Linked, PrTimeline.RefOf(byId[a.PrId]),
            $"PR {byId[a.PrId].Owner}/{byId[a.PrId].Name}#{byId[a.PrId].Number} linked: {byId[a.PrId].Title}", null, now))], ct);
    }

    private async Task RecordGitHubMergeAsync(Guid workspaceId, PrRow row, GitHubPull pull, CancellationToken ct)
    {
        var login = pull.MergedBy ?? "github";
        if (await db.InsertMergeAsync(Ids.New(), workspaceId, row.Id, null, null, row.HeadSha, "github", null, login, pull.MergedAt!.Value, ct) == 0) return;
        await timeline.AppendForPrAsync(workspaceId, row, PrTimeline.Merged, PrTimeline.RefOf(row) with { Via = "github" },
            $"PR {row.Owner}/{row.Name}#{row.Number} merged on GitHub by @{login}", null, pull.MergedAt.Value, ct);
    }

    private static string Cut(string value, int max) => value.Length > max ? value[..max] : value;
}
