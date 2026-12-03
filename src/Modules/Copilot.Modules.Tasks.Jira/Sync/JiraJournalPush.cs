using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraJournalPush(JiraTransactions tx)
{
    private const int Rounds = 20;

    public async Task<int> PushAsync(JiraClient client, Guid workspaceId, Guid itemId, string jiraId, CancellationToken ct)
    {
        var pushed = 0;
        for (var round = 0; round < Rounds; round++)
        {
            var (comments, worklogs) = await tx.WriteAsync(sp => sp.GetRequiredService<TaskJournal>().PendingAsync(workspaceId, itemId, ct), ct);
            if (comments.Count + worklogs.Count == 0) break;
            foreach (var c in comments) await CommentAsync(client, workspaceId, jiraId, c, ct);
            foreach (var w in worklogs) await WorklogAsync(client, workspaceId, jiraId, w, ct);
            pushed += comments.Count + worklogs.Count;
        }
        return pushed;
    }

    private async Task CommentAsync(JiraClient client, Guid workspaceId, string jiraId, CommentRow c, CancellationToken ct)
    {
        var body = c.AuthorName is { Length: > 0 } name ? $"{name} (Copilot):\n\n{c.Body}" : c.Body;
        var id = await client.AddCommentAsync(jiraId, JiraAdf.FromMarkdown(body), ct);
        await MarkAsync(j => j.MarkCommentPushedAsync(workspaceId, c.Id, TaskSources.Jira, id, CancellationToken.None));
    }

    private async Task WorklogAsync(JiraClient client, Guid workspaceId, string jiraId, WorklogRow w, CancellationToken ct)
    {
        var id = await client.AddWorklogAsync(jiraId, w.Seconds, w.StartedAt, ct);
        await MarkAsync(j => j.MarkWorklogPushedAsync(workspaceId, w.Id, TaskSources.Jira, id, CancellationToken.None));
    }

    private Task MarkAsync(Func<TaskJournal, Task> mark) =>
        tx.WriteAsync(async sp => { await mark(sp.GetRequiredService<TaskJournal>()); return 0; }, CancellationToken.None);
}
