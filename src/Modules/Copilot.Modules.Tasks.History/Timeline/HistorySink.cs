using System.Text.Json;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.History.Timeline;

public sealed class HistorySink(ILogger<HistorySink> log) : ITaskTimelineSink
{
    public async ValueTask AppendAsync(IWriteSession db, Guid workspaceId, Guid? projectId, Guid? itemId, string kind, string refJson, string bodyMarkdown,
        Guid? actorPersonId, DateTimeOffset at, CancellationToken ct)
    {
        if (await db.CountEnabledAsync(workspaceId, TaskFeatures.History, ct) < 2) return;
        var reference = string.IsNullOrWhiteSpace(refJson) ? "{}" : refJson;
        var (known, json) = (HistoryKinds.IsKnown(kind), IsJson(reference));
        if (!known || !json)
        {
            log.LogWarning("tasks history skipped a timeline entry of workspace {Workspace}: kind {Kind} known {Known}, ref is JSON {Json}", workspaceId, kind,
                known, json);
            return;
        }
        var body = string.IsNullOrWhiteSpace(bodyMarkdown) ? kind : bodyMarkdown.Length > HistoryKinds.MaxBody ? bodyMarkdown[..HistoryKinds.MaxBody] : bodyMarkdown;
        await db.InsertEntryAsync(Ids.New(), workspaceId, projectId, itemId, kind, reference, body, actorPersonId, null, at, false, ct);
    }

    private static bool IsJson(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
