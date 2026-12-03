using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Journal;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraJournalSync(TaskJournal journal, TaskDirectory directory)
{
    public async Task<int> PullAsync(Guid workspaceId, Guid itemId, JiraJournal? jira, CancellationToken ct)
    {
        if (jira is null || (jira.Comments.Count == 0 && jira.Worklogs.Count == 0)) return 0;
        var (comments, worklogs) = await journal.RefsAsync(workspaceId, itemId, TaskSources.Jira, ct);
        var people = new Dictionary<string, Guid>(StringComparer.Ordinal);
        var added = 0;
        foreach (var c in jira.Comments.Where(c => !comments.Contains(c.Id)))
            if (await journal.ImportCommentAsync(workspaceId, itemId, await PersonAsync(workspaceId, c.Author, people, ct), JiraAdf.Normalize(c.Body),
                    TaskSources.Jira, c.Id, c.At, ct))
                added++;
        foreach (var w in jira.Worklogs.Where(w => !worklogs.Contains(w.Id)))
            if (await journal.ImportWorklogAsync(workspaceId, itemId, await PersonAsync(workspaceId, w.Author, people, ct), w.Seconds, w.StartedAt,
                    w.Note, TaskSources.Jira, w.Id, ct))
                added++;
        return added;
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
