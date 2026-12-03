using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed partial class JiraIssueSync(IWriteSession db, ItemWriter writer, TaskDirectory directory, JiraFieldMap map, IClock clock)
{
    public async Task<JiraOutcome> ApplyAsync(JiraConnectionRow connection, JiraIssue issue, CancellationToken ct)
    {
        var link = await db.LockLinkAsync(connection.WorkspaceId, connection.Id, issue.Id, ct);
        if (link is null) return await CreateAsync(connection, issue, ct);
        if (issue.Updated <= link.JiraUpdated) return JiraOutcome.Unchanged;
        var item = await directory.GetItemAsync(connection.WorkspaceId, link.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var baseline = JiraJson.Snapshot(link.Base);
        List<string> changed = [.. JiraField.All.Where(f => issue.Fields[f] != baseline.GetValueOrDefault(f))];
        var drift = item.Status == issue.Fields[JiraField.Status] && item.StatusCategory != issue.StatusCategory;
        var rename = issue.Key != link.JiraKey && item.Key == link.JiraKey;
        TaskItemChange? change = null;
        if (changed.Count > 0 || drift || rename)
        {
            var fields = await map.FieldsAsync(connection.WorkspaceId, issue, changed, drift, ct);
            change = await writer.ApplyAsync(new TaskItemPatch(connection.WorkspaceId, link.ItemId, rename ? fields with { Key = issue.Key } : fields)
                { At = issue.Updated }, TaskSources.Jira, ct);
        }
        await db.UpdateLinkAsync(connection.WorkspaceId, link.Id, issue.Key, issue.Updated, JiraJson.Of(issue.Fields), clock.UtcNow, ct);
        return change is null ? JiraOutcome.Unchanged : JiraOutcome.Updated;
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
