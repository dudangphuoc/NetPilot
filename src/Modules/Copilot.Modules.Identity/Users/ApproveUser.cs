using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Sessions;
using Copilot.Security;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record ApproveUserCommand(Guid UserId) : ICommand<Guid>;

public sealed class ApproveUserCommandHandler(IWriteSession db, ICurrentUser user, IClock clock) : ICommandHandler<ApproveUserCommand, Guid>
{
    public async ValueTask<Guid> Handle(ApproveUserCommand c, CancellationToken ct)
    {
        var target = await UserAdmin.RequireAsync(db, c.UserId, ct);
        if (target.Status != UserStatuses.Pending) throw new ConflictException("IAM_USER_NOT_PENDING", $"This account is {target.Status}, not waiting for approval");
        var now = clock.UtcNow;
        await db.UserStatusSetAsync(target.Id, UserStatuses.Active, now, user.UserId, ct);
        return await PersonalWorkspace.CreateAsync(db, target.Id, target.Email, target.Name, now, ct);
    }
}
