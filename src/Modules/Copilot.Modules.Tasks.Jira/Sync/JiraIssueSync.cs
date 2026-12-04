using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Workflows;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed partial class JiraIssueSync(IWriteSession db, ItemWriter writer, TaskDirectory directory, JiraFieldMap map,
    JiraJournalSync journal, JiraIssueContent content, IClock clock)
{
    public async Task<JiraOutcome> ApplyAsync(JiraConnectionRow connection, JiraIssue issue, bool force, CancellationToken ct)
    {
        var link = await db.LockLinkAsync(connection.WorkspaceId, connection.Id, issue.Id, ct);
        if (link is null)
            return !force && connection.SyncScope == JiraSyncScopes.Selected ? JiraOutcome.Unchanged : await CreateAsync(connection, issue, ct);
        if (!force && issue.Updated <= link.JiraUpdated) return JiraOutcome.Unchanged;
        if (await directory.GetItemAsync(connection.WorkspaceId, link.ItemId, ct) is null) return JiraOutcome.Unchanged;
        return (await ReconcileAsync(connection, link, issue, true, ct)).Outcome;
    }

    public async Task<JiraOutcome> PullKeyAsync(JiraConnectionRow connection, JiraIssue issue, CancellationToken ct)
    {
        var link = await db.LockLinkAsync(connection.WorkspaceId, connection.Id, issue.Id, ct);
        if (link is null) return await CreateAsync(connection, issue, ct);
        if (await directory.GetItemAsync(connection.WorkspaceId, link.ItemId, ct) is not null)
            return (await ReconcileAsync(connection, link, issue, true, ct)).Outcome;
        var itemId = await CreateItemAsync(connection, issue, ct);
        await db.RepointLinkAsync(connection.WorkspaceId, link.Id, itemId, issue.Key, issue.Updated, JiraJson.Of(issue.Fields), clock.UtcNow, ct);
        await FillAsync(connection, link.Id, itemId, issue, ct);
        return JiraOutcome.Recreated;
    }

    public async Task<JiraReconciled> ReconcileAsync(JiraConnectionRow connection, JiraLinkRow link, JiraIssue issue, bool enqueue, CancellationToken ct)
    {
        var ws = connection.WorkspaceId;
        var item = await directory.GetItemAsync(ws, link.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var local = await map.LocalAsync(item, connection.StoryPointField.Length > 0, ct);
        var policy = JiraConflictPolicy.Parse("");
        var merge = JiraMerge.Merge(Baseline(link.Base, issue), local, issue.Fields, policy, JiraJson.Conflicts(link.Conflict));
        var rename = issue.Key != link.JiraKey && item.Key == link.JiraKey && !await directory.KeyTakenAsync(ws, issue.Key, item.Id, ct);
        TaskItemChange? change = null;
        if (merge.Pull.Count > 0 || rename)
        {
            var fields = await map.FieldsAsync(ws, issue, merge.Pull, ct);
            change = await writer.ApplyAsync(new TaskItemPatch(ws, item.Id, rename ? fields with { Key = issue.Key } : fields) { At = issue.Updated },
                TaskSources.Jira, ct);
        }
        await db.UpdateLinkAsync(ws, link.Id, issue.Key, issue.Updated, JiraJson.Of(merge.Base), JiraJson.Of(merge.Conflicts), clock.UtcNow, ct);
        if (await RememberStatusAsync(ws, link.Id, issue, ct)) await writer.FireWorkflowAsync(ws, item.Id, WorkflowTriggers.JiraStatusChanged, ct);
        if (enqueue && merge.Push.Count > 0) await db.EnqueueOutboxAsync(Ids.New(), ws, item.Id, item.ProjectId, [.. merge.Push], clock.UtcNow, ct);
        await journal.PullAsync(ws, item.Id, issue.Journal, ct);
        await content.ApplyAsync(connection, item.Id, issue, ct);
        return new JiraReconciled(change is null ? JiraOutcome.Unchanged : JiraOutcome.Updated, merge, local, item);
    }

    public async Task<bool> MarkDeletedAsync(Guid workspaceId, Guid itemId, CancellationToken ct)
    {
        var item = await directory.GetItemAsync(workspaceId, itemId, ct);
        if (item is null || item.DeletedRemoteAt is not null) return false;
        await writer.ApplyAsync(new TaskItemPatch(workspaceId, itemId, new TaskItemFields { DeletedRemoteAt = new(clock.UtcNow) }), TaskSources.Jira, ct);
        return true;
    }

    private async Task<JiraOutcome> CreateAsync(JiraConnectionRow connection, JiraIssue issue, CancellationToken ct)
    {
        var itemId = await CreateItemAsync(connection, issue, ct);
        var linkId = Ids.New();
        await db.InsertLinkAsync(linkId, connection.WorkspaceId, connection.Id, issue.Id, issue.Key, itemId, issue.Updated, JiraJson.Of(issue.Fields),
            clock.UtcNow, ct);
        await FillAsync(connection, linkId, itemId, issue, ct);
        return JiraOutcome.Created;
    }

    private async Task FillAsync(JiraConnectionRow connection, Guid linkId, Guid itemId, JiraIssue issue, CancellationToken ct)
    {
        await RememberStatusAsync(connection.WorkspaceId, linkId, issue, ct);
        await journal.PullAsync(connection.WorkspaceId, itemId, issue.Journal, ct);
        await content.ApplyAsync(connection, itemId, issue, ct);
    }

    private async Task<Guid> CreateItemAsync(JiraConnectionRow connection, JiraIssue issue, CancellationToken ct)
    {
        var projectId = (await db.ProjectOfWorkspaceAsync(connection.WorkspaceId, ct))?.Id;
        if (projectId is { } project && ProjectKey().IsMatch(issue.ProjectKey))
            await db.LinkProjectAsync(connection.WorkspaceId, connection.Id, project, issue.ProjectKey, clock.UtcNow, ct);
        var draft = await map.DraftAsync(connection.WorkspaceId, projectId, issue, ct);
        draft = draft with { Key = await FreeKeyAsync(connection.WorkspaceId, issue.Key, ct) };
        return (await writer.CreateAsync(draft, TaskSources.Jira, ct)).ItemId;
    }

    private async Task<string?> FreeKeyAsync(Guid workspaceId, string key, CancellationToken ct)
    {
        if (!await directory.KeyTakenAsync(workspaceId, key, Guid.Empty, ct)) return key;
        var dash = key.LastIndexOf('-');
        if (dash <= 0) return null;
        var next = $"{key[..dash]}-{await db.NextItemNumberAsync(workspaceId, key[..dash], ct)}";
        return await directory.KeyTakenAsync(workspaceId, next, Guid.Empty, ct) ? null : next;
    }

    private Task<bool> RememberStatusAsync(Guid workspaceId, Guid linkId, JiraIssue issue, CancellationToken ct) =>
        db.SetLinkJiraStatusAsync(workspaceId, linkId, issue.Fields.GetValueOrDefault(JiraField.Status) ?? "", issue.StatusCategory, issue.Updated, ct);

    private static Dictionary<string, string?> Baseline(string json, JiraIssue issue)
    {
        var baseline = JiraJson.Snapshot(json);
        foreach (var field in JiraField.All) baseline.TryAdd(field, issue.Fields.GetValueOrDefault(field));
        return baseline;
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,19}$")]
    private static partial Regex ProjectKey();
}
