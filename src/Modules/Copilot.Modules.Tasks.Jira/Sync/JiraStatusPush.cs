using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraStatusPush(JiraTransactions tx, JiraClientFactory clients, JiraAttachmentFetch attachments, IClock clock,
    ILogger<JiraStatusPush> log)
{
    public const string TimelineKind = "task.jira_transitioned";

    public async Task<JiraItemLinkRow> PushAsync(JiraConnectionRow connection, Guid itemId, JiraItemLinkRow link, string transitionId, Guid? actor,
        CancellationToken ct)
    {
        var client = clients.Open(connection);
        var transition = (await client.TransitionsAsync(link.JiraId, ct)).FirstOrDefault(t => t.Id == transitionId)
            ?? throw new PreconditionException("TASKS_JIRA_TRANSITION_UNAVAILABLE",
                $"Jira does not offer transition {transitionId} for {link.JiraKey} from its current status; reload the list");
        await client.TransitionAsync(link.JiraId, transition.Id, ct);
        var issue = await ReadBackAsync(client, connection, link.JiraId);
        var to = issue?.Fields.GetValueOrDefault(JiraField.Status) ?? transition.ToStatus;
        await tx.WriteAsync(async sp => { await TimelineAsync(sp, connection.WorkspaceId, itemId, link, transition, to, actor); return 0; }, CancellationToken.None);
        if (issue is not null) await RecordAsync(connection, issue);
        return await tx.ReadAsync(db => db.GetItemJiraLinkAsync(connection.WorkspaceId, itemId, CancellationToken.None))
            ?? throw new NotFoundException("TASKS_JIRA_LINK_NOT_FOUND", "This task has no Jira issue");
    }

    private async Task TimelineAsync(IServiceProvider sp, Guid workspaceId, Guid itemId, JiraItemLinkRow link, JiraTransition transition, string to, Guid? actor)
    {
        var item = await sp.GetRequiredService<TaskDirectory>().GetItemAsync(workspaceId, itemId, CancellationToken.None);
        var reference = new JsonObject
        {
            ["jira_key"] = link.JiraKey, ["transition_id"] = transition.Id, ["transition"] = transition.Name, ["from"] = link.JiraStatus, ["to"] = to,
        }.ToJsonString();
        var body = $"Moved Jira issue `{Plain(link.JiraKey)}` from `{Plain(link.JiraStatus)}` to `{Plain(to)}` ({Plain(transition.Name)})";
        var db = sp.GetRequiredService<IWriteSession>();
        foreach (var sink in sp.GetServices<ITaskTimelineSink>())
            await sink.AppendAsync(db, workspaceId, item?.ProjectId, itemId, TimelineKind, reference, body, actor, clock.UtcNow, CancellationToken.None);
    }

    private async Task<JiraIssue?> ReadBackAsync(JiraClient client, JiraConnectionRow connection, string jiraId)
    {
        try
        {
            return await JiraPusher.FetchAsync(client, connection, jiraId, attachments, CancellationToken.None);
        }
        catch (Exception e) when (e is AppException or HttpRequestException or System.Text.Json.JsonException)
        {
            log.LogWarning(e, "jira issue {Issue} moved but could not be read back; the next webhook or poll records its status", jiraId);
            return null;
        }
    }

    private async Task RecordAsync(JiraConnectionRow connection, JiraIssue issue)
    {
        try
        {
            await tx.WriteAsync(sp => sp.GetRequiredService<JiraIssueSync>().ApplyAsync(connection, issue, true, CancellationToken.None), CancellationToken.None);
        }
        catch (AppException e)
        {
            log.LogWarning(e, "jira issue {Issue} moved but its status could not be recorded; the next webhook or poll records it", issue.Key);
        }
    }

    private static string Plain(string text) => text.Replace('`', '\'').ReplaceLineEndings(" ");
}
