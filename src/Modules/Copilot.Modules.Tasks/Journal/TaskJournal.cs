using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Journal;

public sealed class TaskJournal(IWriteSession db, IClock clock, IEnumerable<ITaskSyncTarget> targets, TaskNotifier notifier)
{
    public const string Comment = "comment";
    public const string Worklog = "worklog";
    public const string CommentUpdate = "comment_update";
    public const string CommentDelete = "comment_delete";
    public const int MaxBody = 100_000;
    public const int MaxNote = 10_000;
    public const int MaxPushError = 400;

    public async Task<Guid> AddCommentAsync(ItemRow item, Guid? author, Guid? authorUser, string body, CancellationToken ct)
    {
        var (id, at) = (Ids.New(), clock.UtcNow);
        await db.InsertCommentAsync(id, item.WorkspaceId, item.Id, author, authorUser, body, TaskSources.Copilot, null, at, ct);
        await NotifyAsync(new TaskJournalChange(item.WorkspaceId, item.Id, item.ProjectId, Comment, id, at), ct);
        await CommentChangedAsync(item.WorkspaceId, item.Id, ct);
        return id;
    }

    public Task CommentChangedAsync(Guid workspaceId, Guid itemId, CancellationToken ct) =>
        notifier.NotifyAsync(db, workspaceId.ToString(), itemId.ToString(), Comment, ct);

    public async Task CommentEditedAsync(Guid workspaceId, Guid itemId, Guid commentId, string? pushKind, CancellationToken ct)
    {
        if (pushKind is not null && await db.GetItemAsync(workspaceId, itemId, ct) is { } item)
            await NotifyAsync(new TaskJournalChange(workspaceId, itemId, item.ProjectId, pushKind, commentId, clock.UtcNow), ct);
        await CommentChangedAsync(workspaceId, itemId, ct);
    }

    public async Task<Guid> AddWorklogAsync(ItemRow item, Guid? person, int seconds, DateTimeOffset startedAt, string note, CancellationToken ct)
    {
        var id = Ids.New();
        await db.InsertWorklogAsync(id, item.WorkspaceId, item.Id, person, seconds, startedAt, TaskSources.Copilot, null, note, ct);
        await NotifyAsync(new TaskJournalChange(item.WorkspaceId, item.Id, item.ProjectId, Worklog, id, clock.UtcNow), ct);
        return id;
    }

    public async Task<bool> ImportCommentAsync(Guid workspaceId, Guid itemId, Guid? author, string body, string source, string externalId, DateTimeOffset at,
        CancellationToken ct) =>
        await db.InsertCommentAsync(Ids.New(), workspaceId, itemId, author, null, body.Length > MaxBody ? body[..MaxBody] : body, source, externalId, at, ct) > 0;

    public async Task<bool> ImportWorklogAsync(Guid workspaceId, Guid itemId, Guid? person, int seconds, DateTimeOffset startedAt, string note, string source,
        string externalId, CancellationToken ct) =>
        await db.InsertWorklogAsync(Ids.New(), workspaceId, itemId, person, Math.Max(0, seconds), startedAt, source, externalId,
            note.Length > MaxNote ? note[..MaxNote] : note, ct) > 0;

    public async Task<(HashSet<string> Comments, HashSet<string> Worklogs)> RefsAsync(Guid workspaceId, Guid itemId, string source, CancellationToken ct)
    {
        var refs = await db.ListJournalRefsAsync(workspaceId, itemId, source, ct);
        return ([.. refs.Where(r => r.Kind == Comment).Select(r => r.ExternalId)], [.. refs.Where(r => r.Kind == Worklog).Select(r => r.ExternalId)]);
    }

    public async Task<(List<CommentRow> Comments, List<WorklogRow> Worklogs)> PendingAsync(Guid workspaceId, Guid itemId, CancellationToken ct) =>
        (await db.ListPendingCommentsAsync(workspaceId, itemId, ct), await db.ListPendingWorklogsAsync(workspaceId, itemId, ct));

    public Task MarkCommentPushedAsync(Guid workspaceId, Guid id, string system, string externalId, CancellationToken ct) =>
        db.MarkCommentPushedAsync(workspaceId, id, $"{system}:{externalId}", ct);

    public Task MarkWorklogPushedAsync(Guid workspaceId, Guid id, string system, string externalId, CancellationToken ct) =>
        db.MarkWorklogPushedAsync(workspaceId, id, $"{system}:{externalId}", ct);

    public Task MarkCommentRefusedAsync(Guid workspaceId, Guid id, string system, string reason, CancellationToken ct) =>
        db.MarkCommentSkippedAsync(workspaceId, id, PushError(system, reason), ct);

    public Task MarkWorklogRefusedAsync(Guid workspaceId, Guid id, string system, string reason, CancellationToken ct) =>
        db.MarkWorklogSkippedAsync(workspaceId, id, PushError(system, reason), ct);

    private static string PushError(string system, string reason)
    {
        var error = $"{system} {reason}".Trim();
        return error.Length > MaxPushError ? error[..MaxPushError] : error;
    }

    private async Task NotifyAsync(TaskJournalChange change, CancellationToken ct)
    {
        foreach (var target in targets) await target.JournalAsync(change, TaskSources.Copilot, ct);
    }
}
