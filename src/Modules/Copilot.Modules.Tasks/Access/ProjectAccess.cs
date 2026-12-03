using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Access;

public sealed class ProjectAccess(IReadSession db, ICurrentUser user)
{
    public async Task<ProjectDetailRow> RequireAsync(Guid projectId, ProjectRole needed, CancellationToken ct) =>
        Check(await db.ProjectGetAsync(projectId, user.UserId, ct), needed);

    public async Task RequireWorkspaceAsync(Guid workspaceId, ProjectRole needed, CancellationToken ct)
    {
        if (await db.ProjectWorkspaceKindAsync(workspaceId, ct) != "project") return;
        Check(await db.ProjectGetByWorkspaceAsync(workspaceId, user.UserId, ct), needed);
    }

    public async Task<List<ProjectMemberRow>> ListMembersAsync(Guid projectId, CancellationToken ct)
    {
        var roles = await db.ProjectListMembersAsync(projectId, ct);
        var users = (await db.ProjectListUsersAsync([.. roles.Select(r => r.UserId)], ct)).ToDictionary(u => u.Id);
        return [.. roles.Select(r => users.TryGetValue(r.UserId, out var u)
            ? new ProjectMemberRow(r.UserId, u.Email, u.Name, r.Role, r.AddedAt)
            : new ProjectMemberRow(r.UserId, "", "", r.Role, r.AddedAt))];
    }

    private ProjectDetailRow Check(ProjectDetailRow? project, ProjectRole needed)
    {
        if (project is null) throw NotFound();
        if (user.IsSystem) return project;
        if (user.KeyWorkspaceId is { } key && key != project.WorkspaceId) throw NotFound();
        var role = ProjectRoles.Parse(project.Role) ?? throw NotFound();
        if (role < needed)
            throw new ForbiddenException("TASKS_PROJECT_ROLE", $"This needs the {ProjectRoles.Name(needed)} role in the project; you have {project.Role}");
        return project;
    }

    public static NotFoundException NotFound() => new("TASKS_PROJECT_NOT_FOUND", "No such project");
}
