using Copilot.Modules.Tasks.Jira.Client;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraJournalFetch
{
    public static async Task<JiraIssue> CompleteAsync(JiraClient client, JiraIssue issue, CancellationToken ct)
    {
        if (issue.Journal is not { } j || (j.CommentsComplete && j.WorklogsComplete)) return issue;
        var comments = j.CommentsComplete ? j.Comments : await client.CommentsAsync(issue.Id, ct);
        var worklogs = j.WorklogsComplete ? j.Worklogs : await client.WorklogsAsync(issue.Id, ct);
        return issue with { Journal = new JiraJournal(comments, true, worklogs, true) };
    }
}
