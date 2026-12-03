using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraRunner(JiraTransactions tx, JiraClientFactory clients, IClock clock, ILogger<JiraRunner> log)
{
    private const int PageSize = 50;

    public Task<JiraClaim?> ClaimAsync(CancellationToken ct) => tx.WriteAsync(async sp =>
    {
        var db = sp.GetRequiredService<IWriteSession>();
        var (lease, now) = (Ids.New(), clock.UtcNow);
        if (await db.ClaimConnectionAsync(now, lease, ct) is not { } claimed) return null;
        var runId = Ids.New();
        await db.StartRunAsync(runId, claimed.WorkspaceId, claimed.Id, claimed.RunRequestedAt is null ? "schedule" : "manual", now, ct);
        return new JiraClaim(claimed.WorkspaceId, claimed.Id, lease, runId, now);
    }, ct);

    public async Task<JiraSyncRunRow> RunAsync(JiraClaim claim, CancellationToken ct)
    {
        var tally = new JiraTally();
        JiraConnectionRow? connection = null;
        DateTimeOffset? cursor = null;
        string status, error;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(clients.Options.RunTimeout);
        try
        {
            connection = await tx.ReadAsync(db => db.GetConnectionAsync(claim.WorkspaceId, claim.ConnectionId, deadline.Token))
                ?? throw new NotFoundException("TASKS_JIRA_CONNECTION_NOT_FOUND", "The connection was deleted");
            await tx.ScopeAsync(async sp => { await sp.GetRequiredService<TaskPolicies>().RequireEnabledAsync(claim.WorkspaceId, TaskFeatures.Jira, deadline.Token); return 0; });
            cursor = await ImportAsync(connection, claim, tally, deadline.Token);
            (status, error) = (tally.Status, tally.Error());
        }
        catch (Exception e)
        {
            var reason = ct.IsCancellationRequested ? "TASKS_JIRA_INTERRUPTED: the node is stopping"
                : deadline.IsCancellationRequested ? "TASKS_JIRA_LIMIT: the run took too long; the rest follows on the next run" : JiraTally.Describe(e);
            log.LogWarning(e, "jira connection {Connection} run {Run} failed", claim.ConnectionId, claim.RunId);
            (status, error) = ("failed", tally.Error(reason));
        }
        return await FinishAsync(claim, connection, tally, status, error, cursor);
    }

    private async Task<DateTimeOffset?> ImportAsync(JiraConnectionRow connection, JiraClaim claim, JiraTally tally, CancellationToken ct)
    {
        var client = clients.Open(connection);
        var history = new JiraHistoryFetch(client);
        var jql = JiraQuery.Since(connection.Jql, connection.Cursor);
        var fields = JiraField.RequestedWith(connection.StoryPointField);
        DateTimeOffset? seen = null;
        var (count, token) = (0, (string?)null);
        do
        {
            var page = await client.SearchAsync(jql, token, fields, PageSize, ct);
            foreach (var raw in page.Issues)
            {
                if (await ApplyAsync(client, history, connection, raw, tally, ct) is { } u) seen = seen is { } s && s > u ? s : u;
                if (++count < clients.Options.MaxIssuesPerRun) continue;
                tally.Note = $"TASKS_JIRA_LIMIT: read {count} issues; the rest follows on the next run";
                return seen;
            }
            await HoldAsync(claim, ct);
            token = page.NextPageToken;
        }
        while (token is not null);
        return seen;
    }

    private async Task<DateTimeOffset?> ApplyAsync(JiraClient client, JiraHistoryFetch history, JiraConnectionRow connection,
        System.Text.Json.JsonElement raw, JiraTally tally, CancellationToken ct)
    {
        JiraIssue? issue = null;
        try
        {
            issue = JiraIssueParser.Parse(raw, connection.StoryPointField);
            var parsed = await JiraJournalFetch.CompleteAsync(client, issue, ct);
            if (!await LinkedAsync(connection, issue.Id, ct)) parsed = await history.CompleteAsync(parsed, ct);
            tally.Count(await tx.WriteAsync(sp => sp.GetRequiredService<JiraIssueSync>().ApplyAsync(connection, parsed, false, ct), ct));
            return issue.Updated;
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogInformation(e, "jira connection {Connection} issue {Issue} failed", connection.Id, issue?.Key);
            tally.Fail(issue?.Key ?? "issue", e);
            return issue?.Updated;
        }
    }

    private async Task<bool> LinkedAsync(JiraConnectionRow connection, string jiraId, CancellationToken ct) =>
        await tx.WriteAsync(sp => sp.GetRequiredService<IWriteSession>().LockLinkAsync(connection.WorkspaceId, connection.Id, jiraId, ct), ct) is not null;

    private async Task HoldAsync(JiraClaim claim, CancellationToken ct)
    {
        var held = await tx.WriteAsync(sp => sp.GetRequiredService<IWriteSession>().HoldLeaseAsync(claim.WorkspaceId, claim.ConnectionId, claim.Lease, clock.UtcNow, ct), ct);
        if (held == 0) throw new UnavailableException("TASKS_JIRA_INTERRUPTED", "The lease was taken over");
    }

    private async Task<JiraSyncRunRow> FinishAsync(JiraClaim claim, JiraConnectionRow? connection, JiraTally tally, string status, string error,
        DateTimeOffset? cursor)
    {
        var now = clock.UtcNow;
        DateTimeOffset? next = null;
        if (connection is { Enabled: true })
            try { next = JiraSchedule.Next(connection.Cron, connection.Timezone, now); }
            catch (InvalidArgumentException e) { log.LogWarning(e, "jira connection {Connection} has an invalid schedule", claim.ConnectionId); }
        await tx.WriteAsync(sp => sp.GetRequiredService<IWriteSession>().FinishRunAsync(claim.WorkspaceId, claim.ConnectionId, claim.RunId, claim.Lease, status,
            status == "failed" ? null : cursor, tally.Created, tally.Updated, tally.Unchanged, tally.Failed, error, next, claim.StartedAt, now, CancellationToken.None),
            CancellationToken.None);
        await tx.WriteAsync(async sp => { await sp.GetRequiredService<IWriteSession>().TrimRunsAsync(claim.WorkspaceId, claim.ConnectionId, CancellationToken.None); return 0; },
            CancellationToken.None);
        return await tx.ReadAsync(db => db.GetRunAsync(claim.WorkspaceId, claim.RunId, CancellationToken.None))
            ?? throw new NotFoundException("TASKS_JIRA_RUN_NOT_FOUND", "The run disappeared");
    }
}
