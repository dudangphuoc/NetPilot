using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record BulkRemoveCommand(IReadOnlyList<Guid> UserIds, IReadOnlyList<Guid> ProjectIds) : ICommand<PortfolioBulkResult>;

public sealed class BulkRemoveCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, ProjectMembers members)
    : ICommandHandler<BulkRemoveCommand, PortfolioBulkResult>
{
    public async ValueTask<PortfolioBulkResult> Handle(BulkRemoveCommand c, CancellationToken ct)
    {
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
                    await members.RemoveAsync(project, id, ct);
                    await ProjectAudit.WriteAsync(db, clock, project.Id, user.UserId, id, null, ProjectAudit.MemberRemoved, current, ct);
                    result.Applied.Add(new(project.Id, id, "", ""));
                }
            }
        return result;
    }
}
