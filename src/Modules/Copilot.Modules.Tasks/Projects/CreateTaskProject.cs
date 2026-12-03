using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record CreateTaskProjectCommand(string Key, string Name, string? ShortDescription) : ICommand<ProjectDetailRow>;

public sealed class CreateTaskProjectCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectMembers members)
    : ICommandHandler<CreateTaskProjectCommand, ProjectDetailRow>
{
    public async ValueTask<ProjectDetailRow> Handle(CreateTaskProjectCommand c, CancellationToken ct)
    {
        var (key, name, summary) = ProjectRules.Normalize(c.Key, c.Name, c.ShortDescription);
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("TASKS_KEY_SCOPED", "A workspace API key cannot create projects");
        var owner = user.RequireUser();
        var (workspaceId, projectId, now) = (Ids.New(), Ids.New(), clock.UtcNow);
        await db.ProjectInsertWorkspaceAsync(workspaceId, $"p-{workspaceId:N}", name, now, ct);
        await db.ProjectInsertAsync(projectId, workspaceId, key, name, summary, "none", owner, now, ct);
        await db.ProjectUpsertMemberAsync(projectId, owner, ProjectRoles.Owner, owner, now, ct);
        await members.SyncAsync(workspaceId, owner, ProjectRole.Owner, ct);
        return await db.ProjectGetAsync(projectId, owner, ct) ?? throw ProjectAccess.NotFound();
    }
}
