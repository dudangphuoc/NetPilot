using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraIssueContent(IWriteSession db, ItemWriter writer, TaskDirectory directory, TaskNotifier notifier, IClock clock)
{
    public async Task ApplyAsync(JiraConnectionRow connection, Guid itemId, JiraIssue issue, CancellationToken ct)
    {
        var ws = connection.WorkspaceId;
        var added = 0;
        foreach (var a in issue.Attachments.Where(a => a.FileId is not null))
            added += await db.JiraAttachmentInsertAsync(Ids.New(), ws, itemId, a.FileId!.Value, a.Name, a.MediaType, (int)a.Size, a.Inline, a.Id, clock.UtcNow, ct);
        if (added > 0) await notifier.NotifyAsync(db, ws.ToString(), itemId.ToString(), "item", ct);
        if (issue.ParentId is not { Length: > 0 } parentJiraId) return;
        if (await db.JiraLinkedItemAsync(ws, connection.Id, parentJiraId, ct) is not { } parent || parent == itemId) return;
        if (await directory.GetItemAsync(ws, parent, ct) is null) return;
        if (await db.FieldParentCycleAsync(ws, itemId, parent, ct)) return;
        await writer.SetParentAsync(ws, itemId, parent, TaskSources.Jira, null, ct);
    }
}
