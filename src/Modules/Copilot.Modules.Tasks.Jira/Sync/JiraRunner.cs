using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraRunner(JiraTransactions tx, JiraClientFactory clients, JiraAttachmentFetch attachments, IClock clock, ILogger<JiraRunner> log)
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
        var queries = await QueriesAsync(connection, ct);
        if (queries.Count == 0) return null;
        var client = clients.Open(connection);
        var zone = connection.Cursor is null ? TimeZoneInfo.Utc : await client.TimeZoneAsync(ct);
        var read = new JiraRead(client, connection, claim, JiraField.RequestedWith(connection.StoryPointField), tally);
        foreach (var query in queries)
            if (!await ReadAsync(read, JiraQuery.Since(query, connection.Cursor, zone), ct)) break;
        return read.Seen;
    }

    private async Task<List<string>> QueriesAsync(JiraConnectionRow connection, CancellationToken ct)
    {
        if (connection.SyncScope != JiraSyncScopes.Selected) return [connection.Jql];
        var keys = await tx.ReadAsync(db => db.ListTrackedKeysAsync(connection.WorkspaceId, connection.Id, ct));
        HashSet<Guid> live = [.. (await tx.ReadAsync(db => db.ListLiveItemIdsAsync(connection.WorkspaceId, [.. keys.Select(k => k.ItemId)], ct))).Select(r => r.Id)];
        return [.. keys.Where(k => live.Contains(k.ItemId)).Select(k => k.JiraKey).Chunk(PageSize).Select(JiraQuery.Keys)];
    }

    private async Task<bool> ReadAsync(JiraRead read, string jql, CancellationToken ct)
    {
        string? token = null;
        do
        {
            var page = await read.Client.SearchAsync(jql, token, read.Fields, PageSize, ct);
            foreach (var raw in page.Issues)
            {
                if (await ApplyAsync(read.Client, read.Connection, raw, false, read.Tally, ct) is { } u) read.Saw(u);
                if (++read.Count < clients.Options.MaxIssuesPerRun) continue;
                read.Tally.Note = $"TASKS_JIRA_LIMIT: read {read.Count} issues; the rest follows on the next run";
                return false;
            }
            await HoldAsync(read.Claim, ct);
            token = page.NextPageToken;
        }
        while (token is not null);
        return true;
    }

    public Task<DateTimeOffset?> ApplyAsync(JiraClient client, JiraConnectionRow connection, System.Text.Json.JsonElement raw, bool force, JiraTally tally,
        CancellationToken ct) =>
        ApplyAsync(client, connection, raw, tally, (sync, issue) => sync.ApplyAsync(connection, issue, force, ct), ct);

    public Task<DateTimeOffset?> PullKeyAsync(JiraClient client, JiraConnectionRow connection, System.Text.Json.JsonElement raw, JiraTally tally,
        CancellationToken ct) =>
        ApplyAsync(client, connection, raw, tally, (sync, issue) => sync.PullKeyAsync(connection, issue, ct), ct);

    private async Task<DateTimeOffset?> ApplyAsync(JiraClient client, JiraConnectionRow connection, System.Text.Json.JsonElement raw, JiraTally tally,
        Func<JiraIssueSync, JiraIssue, Task<JiraOutcome>> apply, CancellationToken ct)
    {
        JiraIssue? issue = null;
        try
        {
            issue = JiraIssueParser.Parse(raw, connection.StoryPointField);
            var parsed = await attachments.CompleteAsync(client, connection, await JiraJournalFetch.CompleteAsync(client, issue, ct), ct);
            tally.Count(await tx.WriteAsync(sp => apply(sp.GetRequiredService<JiraIssueSync>(), parsed), ct));
            return issue.Updated;
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogInformation(e, "jira connection {Connection} issue {Issue} failed", connection.Id, issue?.Key);
            tally.Fail(issue?.Key ?? "issue", e);
            return issue?.Updated;
        }
    }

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
            try { next = JiraSchedule.NextRun(connection.Cron, connection.Timezone, connection.PollMinutes, now); }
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
