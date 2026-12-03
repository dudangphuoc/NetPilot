using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record RejectUserCommand(Guid UserId) : ICommand<bool>;

public sealed class RejectUserCommandHandler(IWriteSession db) : ICommandHandler<RejectUserCommand, bool>
{
    public async ValueTask<bool> Handle(RejectUserCommand c, CancellationToken ct)
    {
        var target = await UserAdmin.RequireAsync(db, c.UserId, ct);
        if (target.Status != UserStatuses.Pending) throw new ConflictException("IAM_USER_NOT_PENDING", $"Only pending sign-ups can be rejected; this account is {target.Status}");
        await db.DeleteUserAsync(target.Id, ct);
        return true;
    }
}
