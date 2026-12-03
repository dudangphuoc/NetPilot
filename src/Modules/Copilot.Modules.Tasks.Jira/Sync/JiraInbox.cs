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

public sealed class JiraInbox(JiraTransactions tx, JiraClientFactory clients, IClock clock, ILogger<JiraInbox> log)
{
    public const string Deleted = "jira:issue_deleted";

    public async Task<bool> DrainOnceAsync(CancellationToken ct)
    {
        var lease = Ids.New();
        var claim = await tx.WriteAsync(sp => sp.GetRequiredService<IWriteSession>().ClaimInboxAsync(clock.UtcNow, lease, ct), ct);
        if (claim is null) return false;
        try
        {
            await ProcessAsync(claim, ct);
            await Write(db => db.FinishInboxAsync(claim.WorkspaceId, claim.Id, lease, claim.ReceivedAt, CancellationToken.None));
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogInformation(e, "jira webhook for issue {Issue} failed", claim.JiraId);
            var wait = TimeSpan.FromMinutes(Math.Min(60, Math.Pow(2, claim.Attempts)));
            await Write(db => db.DeferInboxAsync(claim.WorkspaceId, claim.Id, lease, claim.Attempts + 1, clock.UtcNow + wait, JiraErrors.Cut(JiraTally.Describe(e)),
                CancellationToken.None));
        }
        return true;
    }

    private async Task ProcessAsync(JiraInboxClaimRow claim, CancellationToken ct)
    {
        var connection = await tx.ReadAsync(db => db.GetConnectionAsync(claim.WorkspaceId, claim.ConnectionId, ct));
        if (connection is null) return;
        try { await tx.ScopeAsync(async sp => { await sp.GetRequiredService<TaskPolicies>().RequireEnabledAsync(claim.WorkspaceId, TaskFeatures.Jira, ct); return 0; }); }
        catch (ForbiddenException) { return; }
        if (await StaleAsync(claim, ct)) return;
        var fields = JiraField.RequestedWith(connection.StoryPointField);
        var client = clients.Open(connection);
        var issue = claim.Event == Deleted || await client.GetIssueAsync(claim.JiraId, fields, ct) is not { } raw
            ? null
            : await JiraJournalFetch.CompleteAsync(client, JiraIssueParser.Parse(raw, connection.StoryPointField), ct);
        await tx.WriteAsync(async sp =>
        {
            var sync = sp.GetRequiredService<JiraIssueSync>();
            var link = await sp.GetRequiredService<IWriteSession>().LockLinkAsync(claim.WorkspaceId, claim.ConnectionId, claim.JiraId, ct);
            if (link is null) return JiraOutcome.Unchanged;
            if (issue is not null) return await sync.ApplyAsync(connection, issue, claim.RemoteUpdated is null, ct);
            await sync.MarkDeletedAsync(claim.WorkspaceId, link.ItemId, ct);
            return JiraOutcome.Unchanged;
        }, ct);
    }

    private async Task<bool> StaleAsync(JiraInboxClaimRow claim, CancellationToken ct)
    {
        if (claim.Event == Deleted || claim.RemoteUpdated is not { } updated) return false;
        var link = await tx.WriteAsync(sp => sp.GetRequiredService<IWriteSession>().LockLinkAsync(claim.WorkspaceId, claim.ConnectionId, claim.JiraId, ct), ct);
        if (link is null || updated > link.JiraUpdated) return false;
        log.LogDebug("jira webhook for issue {Issue} is not newer than the last sync; skipped", claim.JiraId);
        return true;
    }

    private Task Write(Func<IWriteSession, Task> body) =>
        tx.WriteAsync(async sp => { await body(sp.GetRequiredService<IWriteSession>()); return 0; }, CancellationToken.None);
}
