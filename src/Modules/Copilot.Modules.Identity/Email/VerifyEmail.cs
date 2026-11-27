using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Email;

/// <summary>Opens a verification link: the account's address counts as verified and it may sign in.</summary>
[Access(AccessKind.Anonymous)]
public sealed record VerifyEmailCommand(string Token) : ICommand<bool>;

/// <summary>Handles <see cref="VerifyEmailCommand"/>.</summary>
public sealed class VerifyEmailCommandHandler(IWriteSession db, IClock clock, TokenService tokens) : ICommandHandler<VerifyEmailCommand, bool>
{
    public async ValueTask<bool> Handle(VerifyEmailCommand c, CancellationToken ct)
    {
        var userId = await EmailTokens.UseAsync(db, tokens, clock, c.Token, EmailTokens.Verify, ct);
        await db.MarkEmailVerifiedAsync(userId, clock.UtcNow, ct);
        return true;
    }
}
