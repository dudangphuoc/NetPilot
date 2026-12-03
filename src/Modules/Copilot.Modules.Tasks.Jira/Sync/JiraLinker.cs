using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraLinker(IWriteSession db, ItemWriter writer, TaskDirectory directory, IClock clock)
{
    public async Task<JiraLinkRow> LinkCreatedAsync(JiraConnectionRow connection, Guid itemId, string jiraId, string jiraKey,
        IReadOnlyDictionary<string, string?> sent, CancellationToken ct)
    {
        var baseline = sent.Where(p => p.Key != JiraField.Status).ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
        await db.InsertLinkAsync(Ids.New(), connection.WorkspaceId, connection.Id, jiraId, jiraKey, itemId, DateTimeOffset.UnixEpoch, JiraJson.Of(baseline),
            clock.UtcNow, ct);
        return await db.LockLinkByItemAsync(connection.WorkspaceId, itemId, ct)
            ?? throw new NotFoundException("TASKS_JIRA_LINK_NOT_FOUND", "The link just written is missing");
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
        foreach (var field in pushed) baseline[field] = local.GetValueOrDefault(field);
        var updated = after.Updated > link.JiraUpdated ? after.Updated : link.JiraUpdated;
        await db.UpdateLinkAsync(connection.WorkspaceId, link.Id, after.Key, updated, JiraJson.Of(baseline), link.Conflict, clock.UtcNow, ct);
        return true;
    }
}
