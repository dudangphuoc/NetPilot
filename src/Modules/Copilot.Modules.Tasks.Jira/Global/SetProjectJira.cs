using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record SetProjectJiraCommand(Guid ProjectId, Guid GlobalConnectionId, string JiraProjectKey, string Jql, string StoryPointField, string IssueType,
    string Cron, string Timezone, bool Enabled) : ICommand<Guid>;

public sealed class SetProjectJiraCommandHandler(IWriteSession db, ProjectAccess access, ICurrentUser user, JiraOptions options, IClock clock)
    : ICommandHandler<SetProjectJiraCommand, Guid>
{
    public async ValueTask<Guid> Handle(SetProjectJiraCommand command, CancellationToken ct)
    {
        var p = await access.RequireAsync(command.ProjectId, ProjectRole.Admin, ct);
        var now = clock.UtcNow;
        var c = JiraConnectionRules.Normalize(command, options, now);
        var global = await db.GlobalGetAsync(c.GlobalConnectionId, ct)
            ?? throw new InvalidArgumentException("TASKS_JIRA_CONNECTION_NOT_FOUND", "No such Jira connection",
                new Dictionary<string, string> { ["global_connection_id"] = "Pick a Jira connection of the instance" });
        var existing = await db.ProjectConnectionAsync(p.WorkspaceId, p.Id, ct);
        if (existing is { GlobalConnectionId: { } before } && before != global.Id && await db.SiteChangeBlockedAsync(p.WorkspaceId, existing.Id, now, ct))
            throw new ConflictException("TASKS_JIRA_SITE_CHANGE_HAS_LINKS",
                "This project already mirrors Jira issues through its connection (or a sync is running); it cannot switch to another Jira connection");
        var id = existing?.Id ?? Ids.New();
        var next = c.Enabled ? existing is null ? now : JiraSchedule.NextRun(c.Cron, c.Timezone, global.PollMinutes, now) : (DateTimeOffset?)null;
        if (existing is null)
            await db.InsertProjectConnectionAsync(id, p.WorkspaceId, global.Name, c.Jql, c.StoryPointField, c.IssueType, c.Cron, c.Timezone, c.Enabled, next,
                global.Id, user.UserId, now, ct);
        else
            await db.UpdateProjectConnectionAsync(p.WorkspaceId, id, global.Id, c.Jql, c.StoryPointField, c.IssueType, c.Cron, c.Timezone, c.Enabled, next, now, ct);
        if (c.JiraProjectKey.Length > 0) await db.UpsertProjectLinkAsync(p.WorkspaceId, id, p.Id, c.JiraProjectKey, now, ct);
        return id;
    }
}
