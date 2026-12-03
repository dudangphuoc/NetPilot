using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Jira.Status;

[RequiresPermission("tasks.write")]
public sealed record PushJiraStatusCommand(Guid WorkspaceId, Guid ItemId, string TransitionId) : ICommand<JiraItemLinkRow>;

public sealed partial class PushJiraStatusCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, JiraStatusPush push)
    : ICommandHandler<PushJiraStatusCommand, JiraItemLinkRow>
{
    public async ValueTask<JiraItemLinkRow> Handle(PushJiraStatusCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Jira, ct);
        var userId = user.RequireUser();
        var transition = c.TransitionId.Trim();
        if (!TransitionId().IsMatch(transition)) throw new ValidationException(new Dictionary<string, string> { ["transition_id"] = "A transition id listed by Jira" });
        var link = await db.GetItemJiraLinkAsync(c.WorkspaceId, c.ItemId, ct) ?? throw new NotFoundException("TASKS_JIRA_LINK_NOT_FOUND", "This task has no Jira issue");
        var connection = await db.GetConnectionAsync(c.WorkspaceId, link.ConnectionId, ct)
            ?? throw new NotFoundException("TASKS_JIRA_CONNECTION_NOT_FOUND", "No such Jira connection");
        var actor = await db.FindPersonByUserAsync(c.WorkspaceId, userId, ct);
        await db.ReleaseAsync(ct);
        return await push.PushAsync(connection, c.ItemId, link, transition, actor, ct);
    }

    [GeneratedRegex("^[0-9]{1,20}$")]
    private static partial Regex TransitionId();
}
