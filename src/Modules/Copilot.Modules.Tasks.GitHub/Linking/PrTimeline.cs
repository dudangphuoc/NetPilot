using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Linking;

public sealed class PrTimeline(IWriteSession db, IEnumerable<ITaskTimelineSink> sinks)
{
    public const string Linked = "pr.linked";
    public const string Reviewed = "review.submitted";
    public const string Merged = "merge";

    private readonly ITaskTimelineSink[] _sinks = [.. sinks];

    public async Task AppendAsync(Guid workspaceId, IReadOnlyList<TimelineEntry> entries, CancellationToken ct)
    {
        if (_sinks.Length == 0 || entries.Count == 0) return;
        var items = (await db.ListItemRefsAsync(workspaceId, [.. entries.Select(e => e.ItemId).Distinct()], ct)).ToDictionary(i => i.Id);
        foreach (var entry in entries)
        {
            if (!items.TryGetValue(entry.ItemId, out var item)) continue;
            var body = $"**{item.Key}** {entry.Body}";
            var reference = TasksGitHubJson.Of(entry.Ref);
            foreach (var sink in _sinks)
                await sink.AppendAsync(db, workspaceId, item.ProjectId, item.Id, entry.Kind, reference, body, entry.ActorPersonId, entry.At, ct);
        }
    }

    public async Task AppendForPrAsync(Guid workspaceId, PrRow pr, string kind, PrTimelineRef reference, string body, Guid? actor, DateTimeOffset at,
        CancellationToken ct)
    {
        if (_sinks.Length == 0) return;
        var links = await db.LinkedItemsAsync(workspaceId, [pr.Id], ct);
        await AppendAsync(workspaceId, [.. links.Select(l => new TimelineEntry(l.ItemId, kind, reference, body, actor, at))], ct);
    }

    public static PrTimelineRef RefOf(PrRow pr) => new(pr.Id, $"{pr.Owner}/{pr.Name}", pr.Number, pr.Url);
}
