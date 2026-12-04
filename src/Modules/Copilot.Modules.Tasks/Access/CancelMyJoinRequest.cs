using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record CancelMyJoinRequestCommand(Guid RequestId) : ICommand<bool>;

public sealed class CancelMyJoinRequestCommandHandler(IWriteSession db, ICurrentUser user, IClock clock) : ICommandHandler<CancelMyJoinRequestCommand, bool>
{
    public async ValueTask<bool> Handle(CancelMyJoinRequestCommand c, CancellationToken ct)
    {
        var me = user.RequireUser();
        var request = await db.ProjectJoinRequestGetAsync(c.RequestId, clock.UtcNow, ct);
        if (request is null || request.UserId != me) throw new NotFoundException("TASKS_REQUEST_NOT_FOUND", "No such join request");
        if (request.State != ProjectInvites.Pending || !await db.ProjectJoinRequestDecideAsync(request.Id, me, "cancelled", request.Role, clock.UtcNow, ct))
            throw new ConflictException("TASKS_REQUEST_DECIDED", $"This request is already {request.State}");
        var account = await db.ProjectInviteUserAsync(me, ct);
        await ProjectAudit.WriteAsync(db, clock, request.ProjectId, me, me, account?.Email, ProjectAudit.RequestCancelled, request.Role, ct);
        return true;
    }
}
