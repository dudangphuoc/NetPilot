using Copilot.Data;
using Copilot.Modules.Tasks.Comments;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Journal;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraCommentPush(JiraTransactions tx)
{
    public async Task<int> PushAsync(JiraClient client, Guid workspaceId, Guid itemId, string jiraId, CancellationToken ct)
    {
        var ops = await tx.ReadAsync(db => db.CommentPushOpsAsync(workspaceId, itemId, ct));
        var done = 0;
        foreach (var op in ops.Select(o => o.Op))
        {
            var cut = op.IndexOf(':');
            if (cut < 0 || !Guid.TryParse(op[(cut + 1)..], out var commentId)) continue;
            if (await tx.ReadAsync(db => db.CommentGetAsync(workspaceId, commentId, ct)) is not { } comment
                || !CommentRules.PushedToJira(comment.ExternalId)) continue;
            var remoteId = comment.ExternalId![CommentRules.JiraPrefix.Length..];
            if (op[..cut] == TaskJournal.CommentDelete || comment.DeletedAt is not null) await client.DeleteCommentAsync(jiraId, remoteId, ct);
            else await client.UpdateCommentAsync(jiraId, remoteId, JiraAdf.FromMarkdown(JiraJournalPush.CommentBody(comment.Body, null)), ct);
            done++;
        }
        return done;
    }
}
