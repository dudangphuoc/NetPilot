using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.History.Timeline;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed class ReleaseCollector(IReadSession db, ITaskPrSource prs, IClock clock)
{
    public const int MaxTasks = 500;
    public const int MaxDecisions = 200;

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
        var tasks = await db.ListTouchedTasksAsync(workspaceId, projectId, rangeFrom, rangeTo, MaxTasks, ct);
        var decisions = await db.ListEntriesInRangeAsync(workspaceId, projectId, HistoryKinds.Decision, rangeFrom, rangeTo, MaxDecisions, ct);
        return new ReleaseCollection(rangeFrom, rangeTo, last?.Version, ReleaseVersions.SuggestNext(last?.Version),
            [.. pulls.Where(pr => pr.MergedAt is not null).OrderBy(pr => pr.MergedAt)], tasks, decisions);
    }

    private async Task<DateTimeOffset?> DefaultStartAsync(Guid workspaceId, Guid? projectId, string? version, ReleaseRow? last, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(version)) return last?.RangeTo;
        var same = await db.LatestPublishedVersionAsync(workspaceId, projectId, version.Trim(), ct);
        return same is null ? last?.RangeTo : same.RangeFrom;
    }
}
