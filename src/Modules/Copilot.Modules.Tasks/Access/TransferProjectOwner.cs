using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record TransferProjectOwnerCommand(Guid ProjectId, Guid UserId) : ICommand<bool>;

public sealed class TransferProjectOwnerCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access,
    ProjectMembers members)
    : ICommandHandler<TransferProjectOwnerCommand, bool>
{
    public async ValueTask<bool> Handle(TransferProjectOwnerCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Owner, ct);
        var me = user.RequireUser();
        if (c.UserId == me) return true;
        if (await db.ProjectGetMemberRoleAsync(project.Id, c.UserId, ct) is null)
            throw new NotFoundException("TASKS_MEMBER_NOT_FOUND", "The new owner must already be a member");
        await members.SetAsync(project, me, ProjectRole.Admin, me, ct);
        await members.SetAsync(project, c.UserId, ProjectRole.Owner, me, ct);
        await ProjectAudit.WriteAsync(db, clock, project.Id, me, c.UserId, null, ProjectAudit.OwnerTransferred, ProjectRoles.Owner, ct);
        return true;
    }
}
