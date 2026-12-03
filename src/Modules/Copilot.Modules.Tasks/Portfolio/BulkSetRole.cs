using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record BulkSetRoleCommand(IReadOnlyList<Guid> UserIds, IReadOnlyList<Guid> ProjectIds, string Role) : ICommand<PortfolioBulkResult>;

public sealed class BulkSetRoleCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, ProjectMembers members)
    : ICommandHandler<BulkSetRoleCommand, PortfolioBulkResult>
{
    public async ValueTask<PortfolioBulkResult> Handle(BulkSetRoleCommand c, CancellationToken ct)
    {
        var role = ProjectRoles.Grantable(c.Role);
        var projects = await PortfolioTargets.RequireAdminAsync(db, user, access, c.ProjectIds, ct);
        Guid[] users = [.. c.UserIds.Distinct()];
        var roles = await PortfolioTargets.RolesAsync(db, user, projects, users, ct);
        var result = new PortfolioBulkResult([], []);
        foreach (var project in projects)
            foreach (var id in users)
            {
                var current = roles.GetValueOrDefault((project.Id, id));
                if (current is null) result.Skipped.Add(new(project.Id, id, "", PortfolioBulkResult.NotMember));
                else if (current == ProjectRoles.Owner) result.Skipped.Add(new(project.Id, id, "", PortfolioBulkResult.Owner));
                else
                {
                    await members.SetAsync(project, id, role, user.UserId, ct);
                    await ProjectAudit.WriteAsync(db, clock, project.Id, user.UserId, id, null, ProjectAudit.RoleChanged, ProjectRoles.Name(role), ct);
                    result.Applied.Add(new(project.Id, id, "", ""));
                }
            }
        return result;
    }
}
