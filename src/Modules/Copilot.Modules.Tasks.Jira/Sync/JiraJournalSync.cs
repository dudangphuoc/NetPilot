using Copilot.Data;
using Copilot.Modules.Tasks.Comments;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Journal;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraJournalSync(TaskJournal journal, TaskDirectory directory, IWriteSession db, IClock clock)
{
    public async Task<int> PullAsync(Guid workspaceId, Guid itemId, JiraJournal? jira, CancellationToken ct)
    {
        if (jira is null) return 0;
        var changed = await CommentsChangedAsync(workspaceId, itemId, jira, ct);
        if (jira.Comments.Count == 0 && jira.Worklogs.Count == 0)
        {
            if (changed > 0) await journal.CommentChangedAsync(workspaceId, itemId, ct);
            return 0;
        }
        var (comments, worklogs) = await journal.RefsAsync(workspaceId, itemId, TaskSources.Jira, ct);
        var people = new Dictionary<string, Guid>(StringComparer.Ordinal);
        var added = 0;
        var addedComments = 0;
        foreach (var c in jira.Comments.Where(c => !comments.Contains(c.Id)))
            if (await journal.ImportCommentAsync(workspaceId, itemId, await PersonAsync(workspaceId, c.Author, people, ct), JiraAdf.Normalize(c.Body),
                    TaskSources.Jira, c.Id, c.At, ct))
                addedComments++;
        foreach (var w in jira.Worklogs.Where(w => !worklogs.Contains(w.Id)))
            if (await journal.ImportWorklogAsync(workspaceId, itemId, await PersonAsync(workspaceId, w.Author, people, ct), w.Seconds, w.StartedAt,
                    w.Note, TaskSources.Jira, w.Id, ct))
                added++;
        if (changed + addedComments > 0) await journal.CommentChangedAsync(workspaceId, itemId, ct);
        return added + addedComments;
    }

    private async Task<int> CommentsChangedAsync(Guid workspaceId, Guid itemId, JiraJournal jira, CancellationToken ct)
    {
        var changed = 0;
        foreach (var c in jira.Comments.Where(c => c.Updated is { } u && u > c.At))
            changed += await db.CommentUpdateImportedAsync(workspaceId, itemId, TaskSources.Jira, c.Id, Body(c.Body), c.Updated!.Value, ct);
        if (jira.CommentsComplete)
            changed += await db.CommentDeleteMissingAsync(workspaceId, itemId, TaskSources.Jira, [.. jira.Comments.Select(c => c.Id)], clock.UtcNow, ct);
        return changed;
    }

    private static string Body(string body)
    {
        var text = JiraAdf.Normalize(body);
        return text.Length > TaskJournal.MaxBody ? text[..TaskJournal.MaxBody] : text;
    }

    private async Task<Guid?> PersonAsync(Guid workspaceId, JiraPerson? person, Dictionary<string, Guid> people, CancellationToken ct)
    {
        if (person is null) return null;
        if (people.TryGetValue(person.AccountId, out var known)) return known;
        var id = await directory.EnsureJiraPersonAsync(workspaceId, person.AccountId, person.DisplayName, person.Email, ct);
        people[person.AccountId] = id;
        return id;
    }
}
