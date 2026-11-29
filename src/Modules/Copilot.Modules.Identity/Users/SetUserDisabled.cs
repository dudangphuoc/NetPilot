using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record SetUserDisabledCommand(Guid UserId, bool Disabled) : ICommand<bool>;

public sealed class SetUserDisabledCommandHandler(IWriteSession db, ICurrentUser user, IClock clock) : ICommandHandler<SetUserDisabledCommand, bool>
{
    public async ValueTask<bool> Handle(SetUserDisabledCommand c, CancellationToken ct)
    {
        await UserAdmin.RequireAsync(db, c.UserId, ct);
        if (c.Disabled)
        {
            UserAdmin.NotSelf(user, c.UserId, "disable");
            await db.RevokeUserAccessAsync(c.UserId, clock.UtcNow, ct);
        }
        await db.SetUserDisabledAsync(c.UserId, c.Disabled ? clock.UtcNow : null, ct);
        return true;
    }
}
