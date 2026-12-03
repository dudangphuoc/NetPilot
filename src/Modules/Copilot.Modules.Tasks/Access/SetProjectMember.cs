using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record SetProjectMemberCommand(Guid ProjectId, string Email, string Role) : ICommand<ProjectMemberRow>;

public sealed class SetProjectMemberCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, ProjectMembers members)
    : ICommandHandler<SetProjectMemberCommand, ProjectMemberRow>
{
    public async ValueTask<ProjectMemberRow> Handle(SetProjectMemberCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var role = ProjectRoles.Grantable(c.Role);
        var email = c.Email.Trim();
        if (email.Length is 0 or > 254) throw new ValidationException(new Dictionary<string, string> { ["email"] = "1–254 characters" });
        var target = await db.ProjectFindUserByEmailAsync(email, ct) ?? throw new NotFoundException("TASKS_USER_NOT_FOUND", "No account uses this email");
        if (await db.ProjectGetMemberRoleAsync(project.Id, target, ct) == ProjectRoles.Owner)
            throw new ForbiddenException("TASKS_PROJECT_OWNER", "The owner's role changes only through TransferProjectOwner");
        await members.SetAsync(project, target, role, user.UserId, ct);
        var account = (await db.ProjectListUsersAsync([target], ct)).Single();
        return new ProjectMemberRow(target, account.Email, account.Name, ProjectRoles.Name(role), clock.UtcNow);
    }
}
