using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraPusher(JiraTransactions tx, JiraClientFactory clients, JiraJournalPush journal, IClock clock, ILogger<JiraPusher> log)
{
    private static readonly TimeSpan Disabled = TimeSpan.FromMinutes(5);

    public async Task<bool> PushOnceAsync(CancellationToken ct)
    {
        var lease = Ids.New();
        var claim = await tx.WriteAsync(sp => sp.GetRequiredService<IWriteSession>().ClaimOutboxAsync(clock.UtcNow, lease, ct), ct);
        if (claim is null) return false;
        try
        {
            if (await TargetAsync(claim, ct) is { } target)
            {
                if (target.Link is null) await CreateAsync(target, ct);
                else await UpdateAsync(target, target.Link, ct);
            }
            await Write(db => db.FinishOutboxAsync(claim.WorkspaceId, claim.Id, lease, claim.Version, CancellationToken.None));
        }
        catch (ForbiddenException e) when (e.Reason == "TASKS_FEATURE_DISABLED")
        {
            await Write(db => db.DeferOutboxAsync(claim.WorkspaceId, claim.Id, lease, claim.Attempts, clock.UtcNow + Disabled, JiraTally.Describe(e), CancellationToken.None));
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogInformation(e, "jira push of item {Item} failed", claim.ItemId);
            var wait = TimeSpan.FromMinutes(Math.Min(60, Math.Pow(2, claim.Attempts)));
            await Write(db => db.DeferOutboxAsync(claim.WorkspaceId, claim.Id, lease, claim.Attempts + 1, clock.UtcNow + wait, JiraErrors.Cut(JiraTally.Describe(e)),
                CancellationToken.None));
        }
        return true;
    }

    private Task<JiraPushTarget?> TargetAsync(JiraOutboxClaimRow claim, CancellationToken ct) => tx.WriteAsync(async sp =>
    {
        var db = sp.GetRequiredService<IWriteSession>();
        await sp.GetRequiredService<TaskPolicies>().RequireEnabledAsync(claim.WorkspaceId, TaskFeatures.Jira, ct);
        if (await sp.GetRequiredService<TaskDirectory>().GetItemAsync(claim.WorkspaceId, claim.ItemId, ct) is not { DeletedRemoteAt: null } item) return null;
        var link = await db.LockLinkByItemAsync(claim.WorkspaceId, claim.ItemId, ct);
        var project = link is null && item.ProjectId is { } p ? await db.GetProjectLinkAsync(claim.WorkspaceId, p, ct) : null;
        if (link is null && project is null) return null;
        var connection = await db.GetConnectionAsync(claim.WorkspaceId, link?.ConnectionId ?? project!.ConnectionId, ct);
        return connection is null ? null : new JiraPushTarget(item, connection, link, project?.JiraProjectKey);
    }, ct);

    private async Task CreateAsync(JiraPushTarget target, CancellationToken ct)
    {
        var c = target.Connection;
        var client = clients.Open(c);
        var local = await tx.WriteAsync(sp => sp.GetRequiredService<JiraFieldMap>().LocalAsync(target.Item, c.StoryPointField.Length > 0, ct), ct);
        var (id, key) = await client.CreateIssueAsync(JiraRemoteFields.ForCreate(local, target.ProjectKey!, c.IssueType, c.StoryPointField), ct);
        var created = await CreatedAsync(client, c, id);
        var link = await tx.WriteAsync(sp => sp.GetRequiredService<JiraLinker>().LinkCreatedAsync(c, target.Item.Id, id, key, local, created,
            CancellationToken.None), CancellationToken.None);
        await UpdateAsync(target, link, ct, created);
    }

    private async Task<JiraIssue?> CreatedAsync(JiraClient client, JiraConnectionRow c, string id)
    {
        try
        {
            return await FetchAsync(client, c, id, CancellationToken.None);
        }
        catch (Exception e) when (e is AppException or HttpRequestException or System.Text.Json.JsonException)
        {
            log.LogWarning(e, "jira issue {Issue} was created but could not be read back; the link starts from the values sent", id);
            return null;
        }
    }

    private async Task RenameAsync(Guid workspaceId, Guid itemId, string key, CancellationToken ct)
    {
        try
        {
            await tx.WriteAsync(sp => sp.GetRequiredService<JiraLinker>().RenameAsync(workspaceId, itemId, key, ct), ct);
        }
        catch (ConflictException e) when (e.Reason == "TASKS_ITEM_KEY_TAKEN")
        {
            log.LogInformation("jira key {Key} was taken locally meanwhile; item {Item} keeps its key", key, itemId);
        }
    }

    private async Task UpdateAsync(JiraPushTarget target, JiraLinkRow link, CancellationToken ct, JiraIssue? known = null)
    {
        var c = target.Connection;
        var client = clients.Open(c);
        if (link.JiraUpdated == DateTimeOffset.UnixEpoch) await RenameAsync(c.WorkspaceId, link.ItemId, link.JiraKey, ct);
        if ((known ?? await FetchAsync(client, c, link.JiraId, ct)) is not { } remote)
        {
            await tx.WriteAsync(sp => sp.GetRequiredService<JiraIssueSync>().MarkDeletedAsync(c.WorkspaceId, link.ItemId, ct), ct);
            return;
        }
        var reconciled = await tx.WriteAsync(async sp =>
        {
            var fresh = await sp.GetRequiredService<IWriteSession>().LockLinkByItemAsync(c.WorkspaceId, link.ItemId, ct) ?? link;
            return await sp.GetRequiredService<JiraIssueSync>().ReconcileAsync(c, fresh, remote, false, ct);
        }, ct);
        if (reconciled.Merge.Push.Count > 0) await PushFieldsAsync(client, c, link, remote, reconciled, ct);
        await journal.PushAsync(client, c.WorkspaceId, link.ItemId, link.JiraId, ct);
    }

    private async Task PushFieldsAsync(JiraClient client, JiraConnectionRow c, JiraLinkRow link, JiraIssue remote, JiraReconciled reconciled, CancellationToken ct)
    {
        var push = reconciled.Merge.Push;
        var body = JiraRemoteFields.Build(reconciled.Local, push.Where(f => f != JiraField.Status), c.StoryPointField);
        if (body.Count > 0) await client.UpdateIssueAsync(link.JiraId, body, ct);
        if (push.Contains(JiraField.Status)) await TransitionAsync(client, remote, reconciled.Local[JiraField.Status], ct);
        var after = await FetchAsync(client, c, link.JiraId, ct) ?? remote;
        await tx.WriteAsync(sp => sp.GetRequiredService<JiraLinker>().PushedAsync(c, link.ItemId, after, push, reconciled.Local, ct), ct);
    }

    private static async Task<bool> TransitionAsync(JiraClient client, JiraIssue issue, string? status, CancellationToken ct)
    {
        if (status is null || string.Equals(status, issue.Fields[JiraField.Status], StringComparison.OrdinalIgnoreCase)) return false;
        var to = (await client.TransitionsAsync(issue.Id, ct)).FirstOrDefault(t => string.Equals(t.ToStatus, status, StringComparison.OrdinalIgnoreCase))
            ?? throw new PreconditionException("TASKS_JIRA_TRANSITION", $"No Jira transition of {issue.Key} leads to the status {status}");
        await client.TransitionAsync(issue.Id, to.Id, ct);
        return true;
    }

    private static async Task<JiraIssue?> FetchAsync(JiraClient client, JiraConnectionRow c, string id, CancellationToken ct) =>
        await client.GetIssueAsync(id, JiraField.RequestedWith(c.StoryPointField), ct) is { } raw
            ? await JiraJournalFetch.CompleteAsync(client, JiraIssueParser.Parse(raw, c.StoryPointField), ct)
            : null;

    private Task Write(Func<IWriteSession, Task> body) =>
        tx.WriteAsync(async sp => { await body(sp.GetRequiredService<IWriteSession>()); return 0; }, CancellationToken.None);
}
