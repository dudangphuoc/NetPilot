using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Sessions;

/// <summary>Instance admin (or the CLI) sets a user's password and unlocks the account.</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record SetUserPasswordCommand(string Email, string Password) : ICommand<Guid>;

/// <summary>Handles <see cref="SetUserPasswordCommand"/>.</summary>
public sealed class SetUserPasswordCommandHandler(IWriteSession db) : ICommandHandler<SetUserPasswordCommand, Guid>
{
    public async ValueTask<Guid> Handle(SetUserPasswordCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("password", SessionPolicy.IsStrong(c.Password), $"At least {SessionPolicy.MinPasswordLength} characters"));
        var id = await db.FindUserByEmailAsync(c.Email, ct) ?? throw new NotFoundException("IAM_USER_NOT_FOUND", "No user with this email");
        await db.SetPasswordAsync(id, PasswordHasher.Hash(c.Password), ct);
        return id;
    }
}
