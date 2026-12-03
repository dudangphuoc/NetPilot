using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Connections;

[RequiresPermission("tasks.admin")]
public sealed record SaveJiraConnectionCommand(Guid WorkspaceId, Guid? Id, string Name, string BaseUrl, string AuthEmail, string? ApiToken, string Jql,
    string StoryPointField, string IssueType, string Cron, string Timezone, bool Enabled, string? WebhookSecret = null) : ICommand<Guid>
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("WorkspaceId = ").Append(WorkspaceId).Append(", Id = ").Append(Id).Append(", Name = ").Append(Name).Append(", BaseUrl = ").Append(BaseUrl);
        return true;
    }
}

public sealed class SaveJiraConnectionCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, SecretBox box, JiraOptions options, IClock clock)
    : ICommandHandler<SaveJiraConnectionCommand, Guid>
{
    public async ValueTask<Guid> Handle(SaveJiraConnectionCommand command, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(command.WorkspaceId, TaskFeatures.Jira, ct);
        var now = clock.UtcNow;
        var c = JiraConnectionRules.Normalize(command, options, now);
        var id = c.Id ?? Ids.New();
        if (await db.ConnectionNameTakenAsync(c.WorkspaceId, c.Name, id, ct))
            throw new ConflictException("TASKS_JIRA_CONNECTION_NAME_TAKEN", $"Another Jira connection is already called {c.Name}");
        if (c.Id is { } existing && await db.GetConnectionAsync(c.WorkspaceId, existing, ct) is { } stored
            && !string.Equals(stored.BaseUrl, c.BaseUrl, StringComparison.OrdinalIgnoreCase))
            await GuardSiteChangeAsync(c, existing, now, ct);
        var secret = c.ApiToken is { } token ? box.Seal(token, id) : null;
        var hook = c.WebhookSecret is { } webhook ? box.Seal(webhook, id) : null;
        var next = c.Enabled ? c.Id is null ? now : JiraSchedule.Next(c.Cron, c.Timezone, now) : null;
        if (c.Id is null)
            await db.InsertConnectionAsync(id, c.WorkspaceId, c.Name, c.BaseUrl, c.AuthEmail, secret!, box.CurrentVersion, c.Jql, c.StoryPointField, c.IssueType,
                c.Cron, c.Timezone, c.Enabled, next, hook, hook is null ? null : box.CurrentVersion, user.UserId, now, ct);
        else if (await db.UpdateConnectionAsync(c.WorkspaceId, id, c.Name, c.BaseUrl, c.AuthEmail, secret, secret is null ? null : box.CurrentVersion, hook,
                     hook is null ? null : box.CurrentVersion, c.Jql,
                     c.StoryPointField, c.IssueType, c.Cron, c.Timezone, c.Enabled, next, now, ct) is null)
            throw new NotFoundException("TASKS_JIRA_CONNECTION_NOT_FOUND", "No such Jira connection");
        return id;
    }

    private async Task GuardSiteChangeAsync(SaveJiraConnectionCommand c, Guid id, DateTimeOffset now, CancellationToken ct)
    {
        if (c.ApiToken is null)
            throw new ValidationException(new Dictionary<string, string> { ["api_token"] = "Enter the API token again when the site changes" });
        if (await db.SiteChangeBlockedAsync(c.WorkspaceId, id, now, ct))
            throw new ConflictException("TASKS_JIRA_SITE_CHANGE_HAS_LINKS",
                "This connection already mirrors Jira issues of its site (or a sync is running); create a new connection for the other site");
    }
}
