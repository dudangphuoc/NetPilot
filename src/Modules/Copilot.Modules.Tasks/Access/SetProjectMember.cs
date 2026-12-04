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
        var target = await db.ProjectFindUserByEmailAsync(email, ct);
        var current = target is { } id ? await db.ProjectGetMemberRoleAsync(project.Id, id, ct) : null;
        if (target is null || current is null)
            throw new ForbiddenException("TASKS_PROJECT_INVITE_REQUIRED", "Only members' roles change here; invite new people with InviteProjectMember");
        if (current == ProjectRoles.Owner)
            throw new ForbiddenException("TASKS_PROJECT_OWNER", "The owner's role changes only through TransferProjectOwner");
        await members.SetAsync(project, target.Value, role, user.UserId, ct);
        await ProjectAudit.WriteAsync(db, clock, project.Id, user.UserId, target, email, ProjectAudit.RoleChanged, ProjectRoles.Name(role), ct);
        var account = (await db.ProjectListUsersAsync([target.Value], ct)).Single();
        return new ProjectMemberRow(target.Value, account.Email, account.Name, ProjectRoles.Name(role), clock.UtcNow);
    }
}
