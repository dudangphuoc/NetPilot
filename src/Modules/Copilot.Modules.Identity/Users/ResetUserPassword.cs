using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Sessions;
using Copilot.Security;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record ResetUserPasswordCommand(Guid UserId, string Password) : ICommand<bool>;

public sealed class ResetUserPasswordCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<ResetUserPasswordCommand, bool>
{
    public async ValueTask<bool> Handle(ResetUserPasswordCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("password", SessionPolicy.IsStrong(c.Password), $"At least {SessionPolicy.MinPasswordLength} characters"));
        await UserAdmin.RequireAsync(db, c.UserId, ct);
        await db.SetPasswordAsync(c.UserId, PasswordHasher.Hash(c.Password), ct);
        await db.RevokeOtherSessionsAsync(c.UserId, Guid.Empty, clock.UtcNow, ct);
        return true;
    }
}
