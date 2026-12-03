using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record RevokeProjectInviteCommand(Guid ProjectId, Guid InviteId) : ICommand<bool>;

public sealed class RevokeProjectInviteCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access)
    : ICommandHandler<RevokeProjectInviteCommand, bool>
{
    public async ValueTask<bool> Handle(RevokeProjectInviteCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var email = await db.ProjectInviteRevokeAsync(c.InviteId, project.Id, clock.UtcNow, ct)
            ?? throw new NotFoundException("TASKS_INVITE_NOT_FOUND", "No open invite with this id in the project");
        await ProjectAudit.WriteAsync(db, clock, project.Id, user.UserId, null, email, ProjectAudit.InviteRevoked, null, ct);
        return true;
    }
}
