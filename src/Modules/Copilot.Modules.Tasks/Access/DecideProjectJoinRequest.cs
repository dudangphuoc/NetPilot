using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record DecideProjectJoinRequestCommand(Guid RequestId, bool Approve, string Role) : ICommand<ProjectJoinRequestView>;

public sealed class DecideProjectJoinRequestCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, ProjectMembers members)
    : ICommandHandler<DecideProjectJoinRequestCommand, ProjectJoinRequestView>
{
    public async ValueTask<ProjectJoinRequestView> Handle(DecideProjectJoinRequestCommand c, CancellationToken ct)
    {
        var request = await db.ProjectJoinRequestGetAsync(c.RequestId, clock.UtcNow, ct) ?? throw NotFound();
        var project = await access.RequireAsync(request.ProjectId, ProjectRole.Admin, ct);
        if (request.State == ProjectInvites.Expired) throw new ForbiddenException("TASKS_REQUEST_EXPIRED", "This request has expired");
        if (request.State != ProjectInvites.Pending) throw new ConflictException("TASKS_REQUEST_DECIDED", $"This request is already {request.State}");
        var role = Granted(request, c.Role, ProjectRoles.Parse(project.Role) ?? ProjectRole.Owner);
        var target = await db.ProjectInviteUserAsync(request.UserId, ct);
        if (c.Approve) await AccessUsers.RequireActiveAsync(db, request.UserId, ct);
        if (!await db.ProjectJoinRequestDecideAsync(request.Id, user.UserId, c.Approve ? "approved" : "rejected", ProjectRoles.Name(role), clock.UtcNow, ct))
            throw new ConflictException("TASKS_REQUEST_DECIDED", "Someone decided this request first");
        if (c.Approve && await db.ProjectGetMemberRoleAsync(project.Id, request.UserId, ct) is null)
            await members.SetAsync(project, request.UserId, role, user.UserId, ct);
        await ProjectAudit.WriteAsync(db, clock, project.Id, user.UserId, request.UserId, target?.Email,
            c.Approve ? ProjectAudit.RequestApproved : ProjectAudit.RequestRejected, ProjectRoles.Name(role), ct);
        var decided = await db.ProjectJoinRequestGetAsync(request.Id, clock.UtcNow, ct) ?? throw NotFound();
        return new ProjectJoinRequestView(decided, target?.Name ?? "", target?.Email ?? "");
    }

    private static ProjectRole Granted(ProjectJoinRequestRow request, string? wanted, ProjectRole approver)
    {
        var requested = ProjectRoles.Parse(request.Role) ?? ProjectRole.Read;
        if (string.IsNullOrWhiteSpace(wanted)) return requested < approver ? requested : approver;
        var role = ProjectRoles.Grantable(wanted);
        if (role > requested || role > approver)
            throw new ForbiddenException("TASKS_REQUEST_ROLE", $"The role may only be lowered from {request.Role} and never above yours");
        return role;
    }

    private static NotFoundException NotFound() => new("TASKS_REQUEST_NOT_FOUND", "No such join request");
}
