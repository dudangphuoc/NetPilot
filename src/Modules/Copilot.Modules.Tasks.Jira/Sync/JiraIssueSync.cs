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
    JiraJournalSync journal, IClock clock)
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
        var merge = JiraMerge.Merge(Baseline(link.Base, issue), local, issue.Fields, policy, JiraJson.Conflicts(link.Conflict));
        var drift = item.Status == issue.Fields[JiraField.Status] && item.StatusCategory != issue.StatusCategory;
        var rename = issue.Key != link.JiraKey && item.Key == link.JiraKey && !await directory.KeyTakenAsync(ws, issue.Key, item.Id, ct);
        TaskItemChange? change = null;
        if (merge.Pull.Count > 0 || drift || rename)
        {
            var fields = await map.FieldsAsync(ws, issue, merge.Pull, drift, ct);
            change = await writer.ApplyAsync(new TaskItemPatch(ws, item.Id, rename ? fields with { Key = issue.Key } : fields) { At = issue.Updated },
                TaskSources.Jira, ct);
        }
        await db.UpdateLinkAsync(ws, link.Id, issue.Key, issue.Updated, JiraJson.Of(merge.Base), JiraJson.Of(merge.Conflicts), clock.UtcNow, ct);
        if (enqueue && merge.Push.Count > 0) await db.EnqueueOutboxAsync(Ids.New(), ws, item.Id, item.ProjectId, [.. merge.Push], clock.UtcNow, ct);
        await journal.PullAsync(ws, item.Id, issue.Journal, ct);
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
        var draft = await map.DraftAsync(connection.WorkspaceId, projectId, issue, ct);
        if (await directory.KeyTakenAsync(connection.WorkspaceId, issue.Key, Guid.Empty, ct)) draft = draft with { Key = null };
        if (issue.History is [{ From: { } first } start, ..])
            draft = draft with { Status = JiraValues.Status(first) ?? draft.Status, StatusCategory = start.FromCategory };
        var change = await writer.CreateAsync(draft, TaskSources.Jira, ct);
        await ReplayAsync(connection.WorkspaceId, change.ItemId, issue, ct);
        await db.InsertLinkAsync(Ids.New(), connection.WorkspaceId, connection.Id, issue.Id, issue.Key, change.ItemId, issue.Updated, JiraJson.Of(issue.Fields),
            clock.UtcNow, ct);
        await journal.PullAsync(connection.WorkspaceId, change.ItemId, issue.Journal, ct);
        return JiraOutcome.Created;
    }

    private async Task ReplayAsync(Guid workspaceId, Guid itemId, JiraIssue issue, CancellationToken ct)
    {
        if (issue.History.Count == 0) return;
        foreach (var step in issue.History)
            await writer.ApplyAsync(new TaskItemPatch(workspaceId, itemId, new TaskItemFields
                { Status = JiraValues.Status(step.To) ?? step.To, StatusCategory = step.ToCategory }) { At = step.At }, TaskSources.Jira, ct);
        await writer.ApplyAsync(new TaskItemPatch(workspaceId, itemId, new TaskItemFields
            { Status = issue.Fields[JiraField.Status] ?? "To Do", StatusCategory = issue.StatusCategory }) { At = issue.Updated }, TaskSources.Jira, ct);
    }

    private static Dictionary<string, string?> Baseline(string json, JiraIssue issue)
    {
        var baseline = JiraJson.Snapshot(json);
        foreach (var field in JiraField.All) baseline.TryAdd(field, issue.Fields.GetValueOrDefault(field));
        return baseline;
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,19}$")]
    private static partial Regex ProjectKey();
}
