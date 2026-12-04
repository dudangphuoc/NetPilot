using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraJournalPush(JiraTransactions tx, JiraCommentPush edits, ILogger<JiraJournalPush> log)
{
    public const int MaxComment = 32_000;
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
        return pushed + await edits.PushAsync(client, workspaceId, itemId, jiraId, ct);
    }

    public static string CommentBody(CommentRow c) => CommentBody(c.Body, c.AuthorName);

    public static string CommentBody(string text, string? author)
    {
        var body = author is { Length: > 0 } name ? $"{name} (Copilot):\n\n{text}" : text;
        if (body.Length <= MaxComment) return body;
        var cut = char.IsHighSurrogate(body[MaxComment - 2]) ? MaxComment - 2 : MaxComment - 1;
        return body[..cut] + "…";
    }

    private async Task CommentAsync(JiraClient client, Guid workspaceId, string jiraId, CommentRow c, CancellationToken ct)
    {
        var posted = await client.AddCommentAsync(jiraId, JiraAdf.FromMarkdown(CommentBody(c)), ct);
        if (posted.Id is { } id)
            await MarkAsync(sp => sp.GetRequiredService<TaskJournal>().MarkCommentPushedAsync(workspaceId, c.Id, TaskSources.Jira, id, CancellationToken.None));
        else
            await SkipAsync(sp => sp.GetRequiredService<TaskJournal>().MarkCommentRefusedAsync(workspaceId, c.Id, TaskSources.Jira, Reason(posted),
                    CancellationToken.None),
                TaskJournal.Comment, c.Id, posted);
    }

    private async Task WorklogAsync(JiraClient client, Guid workspaceId, string jiraId, WorklogRow w, CancellationToken ct)
    {
        var posted = await client.AddWorklogAsync(jiraId, w.Seconds, w.StartedAt, w.Note, ct);
        if (posted.Id is { } id)
            await MarkAsync(sp => sp.GetRequiredService<TaskJournal>().MarkWorklogPushedAsync(workspaceId, w.Id, TaskSources.Jira, id, CancellationToken.None));
        else
            await SkipAsync(sp => sp.GetRequiredService<TaskJournal>().MarkWorklogRefusedAsync(workspaceId, w.Id, TaskSources.Jira, Reason(posted),
                    CancellationToken.None),
                TaskJournal.Worklog, w.Id, posted);
    }

    private Task SkipAsync(Func<IServiceProvider, Task> mark, string kind, Guid id, JiraPosted posted)
    {
        log.LogWarning("jira refused {Kind} {Id} for good ({Status}); it will not be pushed again", kind, id, posted.Status);
        return MarkAsync(mark);
    }

    private static string Reason(JiraPosted posted) => JiraErrors.Cut($"{posted.Status}: {posted.Error}".TrimEnd(' ', ':'));

    private Task MarkAsync(Func<IServiceProvider, Task> mark) =>
        tx.WriteAsync(async sp => { await mark(sp); return 0; }, CancellationToken.None);
}
