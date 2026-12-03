using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record UpdateTaskProjectCommand(Guid ProjectId, string? Name, string? ShortDescription, string? Readme, string? DefaultRepoOwner,
    string? DefaultRepoName, bool ClearDefaultRepo = false) : ICommand<ProjectDetailRow>;

public sealed class UpdateTaskProjectCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, TaskNotifier notifier)
    : ICommandHandler<UpdateTaskProjectCommand, ProjectDetailRow>
{
    public async ValueTask<ProjectDetailRow> Handle(UpdateTaskProjectCommand c, CancellationToken ct)
    {
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var (_, name, summary) = ProjectRules.Normalize(p.Key, c.Name ?? p.Name, c.ShortDescription ?? p.ShortDescription);
        var readme = c.Readme ?? p.Readme;
        if (readme.Length > ProjectRules.MaxReadme)
            throw new ValidationException(new Dictionary<string, string> { ["readme"] = $"At most {ProjectRules.MaxReadme} characters" });
        var (owner, repo) = c.ClearDefaultRepo ? (null, null)
            : c.DefaultRepoOwner is null && c.DefaultRepoName is null ? (p.DefaultRepoOwner, p.DefaultRepoName)
            : ProjectRules.Repo(c.DefaultRepoOwner, c.DefaultRepoName);
        await db.ProjectUpdateAsync(p.WorkspaceId, p.Id, name, summary, readme, owner, repo, clock.UtcNow, ct);
        await notifier.NotifyAsync(db, p.WorkspaceId.ToString(), "", "member", ct);
        return await db.ProjectGetAsync(p.Id, user.UserId, ct) ?? throw ProjectAccess.NotFound();
    }
}
