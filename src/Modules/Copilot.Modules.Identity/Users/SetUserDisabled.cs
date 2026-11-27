using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Identity.Users;

/// <summary>Disable (signs out every session, revokes API keys; data stays) or enable a user (instance
/// admins).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record SetUserDisabledCommand(Guid UserId, bool Disabled) : ICommand<bool>;

/// <summary>Handles <see cref="SetUserDisabledCommand"/>.</summary>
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
