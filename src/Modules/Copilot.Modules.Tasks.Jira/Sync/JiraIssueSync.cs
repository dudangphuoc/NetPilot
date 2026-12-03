using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed partial class JiraIssueSync(IWriteSession db, ItemWriter writer, TaskDirectory directory, TaskPolicies policies, JiraFieldMap map,
    IClock clock)
{
    public async Task<JiraOutcome> ApplyAsync(JiraConnectionRow connection, JiraIssue issue, bool force, CancellationToken ct)
    {
        var link = await db.LockLinkAsync(connection.WorkspaceId, connection.Id, issue.Id, ct);
        if (link is null) return await CreateAsync(connection, issue, ct);
        if (!force && issue.Updated <= link.JiraUpdated) return JiraOutcome.Unchanged;
        return (await ReconcileAsync(connection, link, issue, true, ct)).Outcome;
    }

    public async Task<JiraReconciled> ReconcileAsync(JiraConnectionRow connection, JiraLinkRow link, JiraIssue issue, bool enqueue, CancellationToken ct)
    {
        var ws = connection.WorkspaceId;
        var item = await directory.GetItemAsync(ws, link.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var local = await map.LocalAsync(item, connection.StoryPointField.Length > 0, ct);
        var policy = JiraConflictPolicy.Parse((await policies.GetAsync(ws, TaskFeatures.Jira, ct)).Settings);
        var merge = JiraMerge.Merge(JiraJson.Snapshot(link.Base), local, issue.Fields, policy, JiraJson.Conflicts(link.Conflict));
        var drift = item.Status == issue.Fields[JiraField.Status] && item.StatusCategory != issue.StatusCategory;
        var rename = issue.Key != link.JiraKey && item.Key == link.JiraKey;
        TaskItemChange? change = null;
        if (merge.Pull.Count > 0 || drift || rename)
        {
            var fields = await map.FieldsAsync(ws, issue, merge.Pull, drift, ct);
            change = await writer.ApplyAsync(new TaskItemPatch(ws, item.Id, rename ? fields with { Key = issue.Key } : fields) { At = issue.Updated },
                TaskSources.Jira, ct);
        }
        await db.UpdateLinkAsync(ws, link.Id, issue.Key, issue.Updated, JiraJson.Of(merge.Base), JiraJson.Of(merge.Conflicts), clock.UtcNow, ct);
        if (enqueue && merge.Push.Count > 0) await db.EnqueueOutboxAsync(Ids.New(), ws, item.Id, item.ProjectId, [.. merge.Push], clock.UtcNow, ct);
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
        Guid? projectId = null;
        if (ProjectKey().IsMatch(issue.ProjectKey))
        {
            projectId = await directory.EnsureProjectAsync(connection.WorkspaceId, issue.ProjectKey, issue.ProjectName, ct);
            await db.LinkProjectAsync(connection.WorkspaceId, connection.Id, projectId.Value, issue.ProjectKey, clock.UtcNow, ct);
        }
        var change = await writer.CreateAsync(await map.DraftAsync(connection.WorkspaceId, projectId, issue, ct), TaskSources.Jira, ct);
        await db.InsertLinkAsync(Ids.New(), connection.WorkspaceId, connection.Id, issue.Id, issue.Key, change.ItemId, issue.Updated, JiraJson.Of(issue.Fields),
            clock.UtcNow, ct);
        return JiraOutcome.Created;
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,19}$")]
    private static partial Regex ProjectKey();
}
