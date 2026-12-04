using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record RemoveProjectMemberCommand(Guid ProjectId, Guid UserId) : ICommand<bool>;

public sealed class RemoveProjectMemberCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, ProjectMembers members)
    : ICommandHandler<RemoveProjectMemberCommand, bool>
{
    public async ValueTask<bool> Handle(RemoveProjectMemberCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var role = await db.ProjectGetMemberRoleAsync(project.Id, c.UserId, ct) ?? throw new NotFoundException("TASKS_MEMBER_NOT_FOUND", "Not a member");
        if (role == ProjectRoles.Owner) throw new ForbiddenException("TASKS_PROJECT_OWNER", "The owner cannot be removed; transfer ownership first");
        await members.RemoveAsync(project, c.UserId, ct);
        await ProjectAudit.WriteAsync(db, clock, project.Id, user.UserId, c.UserId, null, ProjectAudit.MemberRemoved, role, ct);
        return true;
    }
}
