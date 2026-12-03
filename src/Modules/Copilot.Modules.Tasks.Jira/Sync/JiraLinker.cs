using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraLinker(IWriteSession db, ItemWriter writer, IClock clock)
{
    public async Task<bool> LinkCreatedAsync(JiraConnectionRow connection, ItemRow item, JiraIssue issue, CancellationToken ct)
    {
        await db.InsertLinkAsync(Ids.New(), connection.WorkspaceId, connection.Id, issue.Id, issue.Key, item.Id, issue.Updated, JiraJson.Of(issue.Fields),
            clock.UtcNow, ct);
        if (item.Key == issue.Key) return true;
        try
        {
            await writer.ApplyAsync(new TaskItemPatch(connection.WorkspaceId, item.Id, new TaskItemFields { Key = issue.Key }), TaskSources.Jira, ct);
            return true;
        }
        catch (ConflictException e) when (e.Reason == "TASKS_ITEM_KEY_TAKEN") { return false; }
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
