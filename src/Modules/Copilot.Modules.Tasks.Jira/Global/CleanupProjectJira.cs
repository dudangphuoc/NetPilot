using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record CleanupProjectJiraCommand(Guid ProjectId, string KeepKeys, bool DryRun) : ICommand<JiraCleanupResult>;

public sealed class CleanupProjectJiraCommandHandler(IWriteSession db, ProjectAccess access, ICurrentUser user, ItemRemover remover)
    : ICommandHandler<CleanupProjectJiraCommand, JiraCleanupResult>
{
    public const int MaxKeepKeys = 2000;
    private const int SampleSize = 20;

    public async ValueTask<JiraCleanupResult> Handle(CleanupProjectJiraCommand c, CancellationToken ct)
    {
        var keep = JiraKeyPull.ParseKeys(c.KeepKeys, MaxKeepKeys);
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var link = await db.ProjectConnectionAsync(p.WorkspaceId, p.Id, ct)
            ?? throw new PreconditionException("TASKS_JIRA_PROJECT_UNBOUND", "This project is not bound to a Jira connection yet");
        if (link.SyncScope != JiraSyncScopes.Selected)
            throw new PreconditionException("TASKS_JIRA_SCOPE_ALL",
                "This project syncs the whole Jira project; switch it to sync only selected issues before removing the others");
        HashSet<Guid> live = [.. (await db.ListProjectItemIdsAsync(p.WorkspaceId, p.Id, ct)).Select(r => r.Id)];
        var rows = (await db.ListOutOfScopeLinksAsync(p.WorkspaceId, link.Id, [.. keep], ct)).Where(r => live.Contains(r.ItemId)).ToList();
        var sample = rows.Take(SampleSize).Select(r => r.JiraKey).ToList();
        if (c.DryRun || rows.Count == 0) return new JiraCleanupResult(rows.Count, sample);
        var actor = user.UserId is { } u ? await db.FindPersonByUserAsync(p.WorkspaceId, u, ct) : null;
        var deleted = await remover.RemoveAsync(p.WorkspaceId, p.Id, [.. rows.Select(r => r.ItemId)], TaskSources.Copilot, actor, ct);
        return new JiraCleanupResult(deleted.Count, sample);
    }
}
