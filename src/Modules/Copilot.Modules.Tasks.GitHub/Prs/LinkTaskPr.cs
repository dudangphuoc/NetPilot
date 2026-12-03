using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Linking;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Prs;

[RequiresPermission("tasks.write")]
public sealed record LinkTaskPrCommand(Guid WorkspaceId, Guid ItemId, Guid RepoId, int Number) : ICommand<List<TaskPrRow>>;

public sealed class LinkTaskPrCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, GitHubClient client, GitHubAccess access,
    PrStore prs, PrTimeline timeline, PrWorkflow workflow, ProjectAccess project) : ICommandHandler<LinkTaskPrCommand, List<TaskPrRow>>
{
    public async ValueTask<List<TaskPrRow>> Handle(LinkTaskPrCommand c, CancellationToken ct)
    {
        await project.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var userId = user.RequireUser();
        if (c.Number <= 0) throw new ValidationException(new Dictionary<string, string> { ["number"] = "A pull request number > 0" });
        var item = await db.GetItemAsync(c.WorkspaceId, c.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var repo = await db.GetRepoAsync(c.WorkspaceId, c.RepoId, ct) ?? throw new NotFoundException("TASKS_GITHUB_REPO_NOT_FOUND", "No such repo");
        var token = await access.RepoTokenAsync(db, c.WorkspaceId, repo, ct);
        var pull = await GitHubCall.RunAsync(() => client.PullAsync(token, repo.Owner, repo.Name, c.Number, ct));
        var row = (await prs.UpsertAsync(c.WorkspaceId, repo.Id, [pull], ct)).Single();
        var now = clock.UtcNow;
        if (await db.LinkManualAsync(c.WorkspaceId, item.Id, row.Id, userId, now, ct))
        {
            var actor = await db.FindPersonByUserAsync(c.WorkspaceId, userId, ct);
            await timeline.AppendAsync(c.WorkspaceId, [new TimelineEntry(item.Id, PrTimeline.Linked, PrTimeline.RefOf(row),
                $"PR {row.Owner}/{row.Name}#{row.Number} linked: {row.Title}", actor, now)], ct);
            await workflow.FireAsync(c.WorkspaceId, [item.Id], PrWorkflow.PrLinked, ct);
        }
        return await db.ListItemPrsAsync(c.WorkspaceId, item.Id, ct);
    }
}
