using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.History.Timeline;

public sealed class HistorySink : ITaskTimelineSink
{
    public async ValueTask AppendAsync(IWriteSession db, Guid workspaceId, Guid? projectId, Guid? itemId, string kind, string refJson, string bodyMarkdown,
        Guid? actorPersonId, DateTimeOffset at, CancellationToken ct)
    {
        if (await db.CountEnabledAsync(workspaceId, TaskFeatures.History, ct) < 2) return;
        if (!HistoryKinds.IsKnown(kind)) throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown timeline kind");
        var body = string.IsNullOrWhiteSpace(bodyMarkdown) ? kind : bodyMarkdown.Length > HistoryKinds.MaxBody ? bodyMarkdown[..HistoryKinds.MaxBody] : bodyMarkdown;
        await db.InsertEntryAsync(Ids.New(), workspaceId, projectId, itemId, kind, string.IsNullOrWhiteSpace(refJson) ? "{}" : refJson, body, actorPersonId, null,
            at, false, ct);
    }
}
