using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.History.Timeline;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed class ReleaseCollector(IReadSession db, ITaskPrSource prs, IClock clock, KnowledgeSearch knowledge, ILogger<ReleaseCollector> log)
{
    public const int MaxTasks = 500;
    public const int MaxDecisions = 200;
    private const int MaxScan = 5000;
    public const int MaxKnowledge = 6;

    public async Task<ReleaseCollection> CollectAsync(Guid workspaceId, Guid? projectId, DateTimeOffset? from, DateTimeOffset? to, string? version,
        CancellationToken ct)
    {
        if (projectId is { } p && !await db.ItemRefsExistAsync(workspaceId, p, null, ct))
            throw new NotFoundException("TASKS_PROJECT_NOT_FOUND", "No such project");
        var last = await db.LastPublishedReleaseAsync(workspaceId, projectId, ct);
        var rangeTo = to ?? clock.UtcNow;
        var rangeFrom = from ?? await DefaultStartAsync(workspaceId, projectId, version, last, ct);
        if (rangeFrom >= rangeTo) throw new ValidationException(new Dictionary<string, string> { ["range"] = "from must be before to" });
        var pulls = await prs.ListMergedAsync(workspaceId, rangeFrom ?? DateTimeOffset.UnixEpoch, rangeTo, ct);
        var touched = await db.ListTouchedTasksAsync(workspaceId, projectId, rangeFrom, rangeTo, MaxScan, ct);
        var decided = await db.ListEntriesInRangeAsync(workspaceId, projectId, HistoryKinds.Decision, rangeFrom, rangeTo, MaxScan, ct);
        Guid[] ids = [.. touched.Select(t => t.ItemId).Concat(decided.Where(d => d.ItemId is not null).Select(d => d.ItemId!.Value)).Distinct()];
        HashSet<Guid> live = ids.Length == 0 ? [] : (await db.LiveItemIdsAsync(workspaceId, ids, ct)).Select(r => r.ItemId).ToHashSet();
        List<ReleaseTaskRow> tasks = [.. touched.Where(t => live.Contains(t.ItemId)).Take(MaxTasks)];
        List<EntryRow> decisions = [.. decided.Where(d => d.ItemId is not { } i || live.Contains(i)).Take(MaxDecisions)];
        return new ReleaseCollection(rangeFrom, rangeTo, last?.Version, ReleaseVersions.SuggestNext(last?.Version),
            [.. pulls.Where(pr => pr.MergedAt is not null).OrderBy(pr => pr.MergedAt)], tasks, decisions);
    }

    private async Task<DateTimeOffset?> DefaultStartAsync(Guid workspaceId, Guid? projectId, string? version, ReleaseRow? last, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(version)) return last?.RangeTo;
        var same = await db.LatestPublishedVersionAsync(workspaceId, projectId, version.Trim(), ct);
        return same is null ? last?.RangeTo : same.RangeFrom;
    }

    public async Task<ReleaseSources> SourcesAsync(Guid workspaceId, Guid userId, ReleaseCollection collected, string version, CancellationToken ct)
    {
        Guid[] ids = [.. collected.Tasks.Select(t => t.ItemId)];
        List<ReleaseItemDetailRow> items = ids.Length == 0 ? [] : await db.ListReleaseItemDetailsAsync(workspaceId, ids, ct);
        List<ReleaseJiraLinkRow> jira = ids.Length == 0 ? [] : await db.ListReleaseJiraLinksAsync(workspaceId, ids, ct);
        var query = string.Join(' ', [$"release {version}", .. items.Take(20).Select(i => i.Title)]);
        return new ReleaseSources(items, jira.ToDictionary(j => j.ItemId), await KnowledgeAsync(workspaceId, userId, query, ct));
    }

    private async Task<List<string>> KnowledgeAsync(Guid workspaceId, Guid userId, string query, CancellationToken ct)
    {
        try
        {
            var (hits, related) = await knowledge.SearchAsync(workspaceId, userId, null, query, MaxKnowledge, ct);
            return [.. hits.Select(h => $"{h.SourceName}: {h.Text}"), .. related.Select(r => $"{r[0]} —{r[1]}→ {r[2]}")];
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "release draft of workspace {Workspace} goes on without project knowledge", workspaceId);
            return [];
        }
    }
}
