using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Sessions;
using Copilot.Security;

namespace Copilot.Modules.Identity.Email;

/// <summary>Sets a new password from a reset link: clears the lockout, signs out every session and counts the address
/// as verified (the link reached its inbox).</summary>
[Access(AccessKind.Anonymous)]
public sealed record ResetPasswordCommand(string Token, string NewPassword) : ICommand<int>;

/// <summary>Handles <see cref="ResetPasswordCommand"/>; returns how many sessions were signed out.</summary>
public sealed class ResetPasswordCommandHandler(IWriteSession db, IClock clock, TokenService tokens) : ICommandHandler<ResetPasswordCommand, int>
{
    public async ValueTask<int> Handle(ResetPasswordCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("new_password", SessionPolicy.IsStrong(c.NewPassword), $"At least {SessionPolicy.MinPasswordLength} characters"));
        var userId = await EmailTokens.UseAsync(db, tokens, clock, c.Token, EmailTokens.Reset, ct);
        var now = clock.UtcNow;
        await db.SetPasswordAsync(userId, PasswordHasher.Hash(c.NewPassword), ct);
        await db.ResetLoginFailuresAsync(userId, ct);
        await db.MarkEmailVerifiedAsync(userId, now, ct);
        return await db.RevokeOtherSessionsAsync(userId, Guid.Empty, now, ct);
    }
}
