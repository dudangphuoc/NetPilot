using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Conflicts;

[RequiresPermission("tasks.write")]
public sealed record ResolveJiraConflictCommand(Guid WorkspaceId, Guid ItemId, string Field, string Keep) : ICommand<bool>;

public sealed class ResolveJiraConflictCommandHandler(IWriteSession db, TaskPolicies policies, IClock clock) : ICommandHandler<ResolveJiraConflictCommand, bool>
{
    public const string KeepJira = "jira";
    public const string KeepCopilot = "copilot";

    public async ValueTask<bool> Handle(ResolveJiraConflictCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Jira, ct);
        if (c.Keep is not (KeepJira or KeepCopilot))
            throw new ValidationException(new Dictionary<string, string> { ["keep"] = $"One of {KeepJira}, {KeepCopilot}" });
        var link = await db.LockLinkByItemAsync(c.WorkspaceId, c.ItemId, ct) ?? throw new NotFoundException("TASKS_JIRA_LINK_NOT_FOUND", "This task has no Jira issue");
        var conflicts = JiraJson.Conflicts(link.Conflict);
        if (!conflicts.Remove(c.Field, out var value)) throw new NotFoundException("TASKS_JIRA_CONFLICT_NOT_FOUND", $"No conflict on {c.Field}");
        var baseline = JiraJson.Snapshot(link.Base);
        baseline[c.Field] = c.Keep == KeepJira ? value.Local : value.Remote;
        var now = clock.UtcNow;
        await db.UpdateLinkAsync(c.WorkspaceId, link.Id, link.JiraKey, link.JiraUpdated, JiraJson.Of(baseline), JiraJson.Of(conflicts), now, ct);
        if (c.Keep == KeepJira) await db.EnqueueInboxAsync(Ids.New(), c.WorkspaceId, link.ConnectionId, link.JiraId, "resolve", now, null, ct);
        else await db.EnqueueOutboxAsync(Ids.New(), c.WorkspaceId, c.ItemId, null, [c.Field], now, ct);
        return true;
    }
}
