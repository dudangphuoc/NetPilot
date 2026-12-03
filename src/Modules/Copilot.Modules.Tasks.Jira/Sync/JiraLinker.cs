using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraLinker(IWriteSession db, ItemWriter writer, TaskDirectory directory, JiraFieldMap map, IClock clock)
{
    public async Task<JiraLinkRow> LinkCreatedAsync(JiraConnectionRow connection, Guid itemId, string jiraId, string jiraKey,
        IReadOnlyDictionary<string, string?> sent, JiraIssue? created, CancellationToken ct)
    {
        var baseline = await BaselineAsync(connection, itemId, sent, created, ct);
        await db.InsertLinkAsync(Ids.New(), connection.WorkspaceId, connection.Id, jiraId, jiraKey, itemId, DateTimeOffset.UnixEpoch, JiraJson.Of(baseline),
            clock.UtcNow, ct);
        return await db.LockLinkByItemAsync(connection.WorkspaceId, itemId, ct)
            ?? throw new NotFoundException("TASKS_JIRA_LINK_NOT_FOUND", "The link just written is missing");
    }

    private async Task<Dictionary<string, string?>> BaselineAsync(JiraConnectionRow connection, Guid itemId, IReadOnlyDictionary<string, string?> sent,
        JiraIssue? created, CancellationToken ct)
    {
        var fields = sent.Keys.Where(f => f != JiraField.Status).ToList();
        if (created is null || await directory.GetItemAsync(connection.WorkspaceId, itemId, ct) is not { } item)
            return fields.ToDictionary(f => f, f => sent[f], StringComparer.Ordinal);
        var now = await map.LocalAsync(item, connection.StoryPointField.Length > 0, ct);
        return fields.ToDictionary(f => f, f => now.GetValueOrDefault(f) == sent[f] ? sent[f] : created.Fields.GetValueOrDefault(f), StringComparer.Ordinal);
    }

    public async Task<bool> RenameAsync(Guid workspaceId, Guid itemId, string jiraKey, CancellationToken ct)
    {
        if (await directory.GetItemAsync(workspaceId, itemId, ct) is not { } item || item.Key == jiraKey) return false;
        if (await directory.KeyTakenAsync(workspaceId, jiraKey, itemId, ct)) return false;
        await writer.ApplyAsync(new TaskItemPatch(workspaceId, itemId, new TaskItemFields { Key = jiraKey }), TaskSources.Jira, ct);
        return true;
    }

    public async Task<bool> PushedAsync(JiraConnectionRow connection, Guid itemId, JiraIssue after, IReadOnlyList<string> pushed,
        IReadOnlyDictionary<string, string?> local, CancellationToken ct)
    {
        if (await db.LockLinkByItemAsync(connection.WorkspaceId, itemId, ct) is not { } link) return false;
        var baseline = JiraJson.Snapshot(link.Base);
        var moved = MovedElsewhere(after, pushed, baseline, JiraJson.Conflicts(link.Conflict));
        foreach (var field in pushed) baseline[field] = local.GetValueOrDefault(field);
        var updated = !moved && after.Updated > link.JiraUpdated ? after.Updated : link.JiraUpdated;
        await db.UpdateLinkAsync(connection.WorkspaceId, link.Id, after.Key, updated, JiraJson.Of(baseline), link.Conflict, clock.UtcNow, ct);
        return true;
    }

    private static bool MovedElsewhere(JiraIssue after, IReadOnlyList<string> pushed, IReadOnlyDictionary<string, string?> baseline,
        IReadOnlyDictionary<string, JiraConflictValue> conflicts) =>
        JiraField.All.Where(f => !pushed.Contains(f)).Any(f => conflicts.TryGetValue(f, out var c)
            ? c.Remote != after.Fields.GetValueOrDefault(f)
            : baseline.TryGetValue(f, out var b) && b != after.Fields.GetValueOrDefault(f));
}
