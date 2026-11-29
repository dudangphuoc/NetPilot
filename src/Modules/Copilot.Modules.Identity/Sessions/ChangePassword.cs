using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Sessions;

[Access(AccessKind.Authenticated)]
public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : ICommand<int>;

public sealed class ChangePasswordCommandHandler(IWriteSession db, IClock clock, ICurrentUser user) : ICommandHandler<ChangePasswordCommand, int>
{
    public async ValueTask<int> Handle(ChangePasswordCommand c, CancellationToken ct)
    {
        var id = user.RequireUser();
        IdentityRules.Require(("new_password", SessionPolicy.IsStrong(c.NewPassword), $"At least {SessionPolicy.MinPasswordLength} characters"));
        var stored = await db.GetPasswordHashAsync(id, ct);
        if (stored is null || !PasswordHasher.Verify(c.CurrentPassword, stored))
            throw new ForbiddenException("IAM_INVALID_CREDENTIALS", "Current password is incorrect");
        await db.SetPasswordAsync(id, PasswordHasher.Hash(c.NewPassword), ct);
        return await db.RevokeOtherSessionsAsync(id, user.SessionId ?? Guid.Empty, clock.UtcNow, ct);
    }
}
