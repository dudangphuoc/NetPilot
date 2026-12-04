using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Portfolio;

public static class PortfolioTargets
{
    public static async Task<List<ProjectDetailRow>> RequireAdminAsync(IReadSession db, ICurrentUser user, ProjectAccess access,
        IReadOnlyCollection<Guid> projectIds, CancellationToken ct)
    {
        var scope = await new PortfolioScope(db, user).ProjectsAsync(projectIds.Count == 0 ? [Guid.Empty] : projectIds, ct);
        var projects = new List<ProjectDetailRow>(scope.Count);
        foreach (var p in scope) projects.Add(await access.RequireAsync(p.ProjectId, ProjectRole.Admin, ct));
        return projects;
    }

    public static async Task<Dictionary<(Guid Project, Guid User), string>> RolesAsync(IReadSession db, ICurrentUser user,
        List<ProjectDetailRow> projects, Guid[] userIds, CancellationToken ct)
    {
        if (projects.Count == 0 || userIds.Length == 0) return [];
        var rows = await db.PortfolioMemberRolesAsync(user.RequireUser(), [.. projects.Select(p => p.Id)], userIds, ct);
        return rows.ToDictionary(r => (r.ProjectId, r.UserId), r => r.Role);
    }
}
