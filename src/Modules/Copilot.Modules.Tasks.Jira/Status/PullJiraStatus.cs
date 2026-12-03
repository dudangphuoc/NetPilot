using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Jira.Status;

[RequiresPermission("tasks.admin")]
public sealed record PullJiraStatusCommand(Guid WorkspaceId, Guid? ItemId, Guid? ProjectId) : ICommand<JiraPullResult>;

public sealed class PullJiraStatusCommandHandler(IWriteSession db, TaskPolicies policies, JiraManualPull pull) : ICommandHandler<PullJiraStatusCommand, JiraPullResult>
{
    public async ValueTask<JiraPullResult> Handle(PullJiraStatusCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Jira, ct);
        Guid[] scope = c.ItemId is { } item ? [item]
            : c.ProjectId is { } project ? [.. (await db.ListProjectItemIdsAsync(c.WorkspaceId, project, ct)).Select(r => r.Id)]
            : [];
        var links = await db.ListLinksToPullAsync(c.WorkspaceId, c.ItemId is null && c.ProjectId is null, scope, JiraManualPull.MaxLinks, ct);
        if (c.ItemId is not null && links.Count == 0) throw new NotFoundException("TASKS_JIRA_LINK_NOT_FOUND", "This task has no Jira issue");
        await db.ReleaseAsync(ct);
        return await pull.PullAsync(c.WorkspaceId, links, ct);
    }
}
