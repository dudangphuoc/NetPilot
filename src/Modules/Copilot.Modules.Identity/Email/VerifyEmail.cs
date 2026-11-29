using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Email;

[Access(AccessKind.Anonymous)]
public sealed record VerifyEmailCommand(string Token) : ICommand<bool>;

public sealed class VerifyEmailCommandHandler(IWriteSession db, IClock clock, TokenService tokens) : ICommandHandler<VerifyEmailCommand, bool>
{
    public async ValueTask<bool> Handle(VerifyEmailCommand c, CancellationToken ct)
    {
        var userId = await EmailTokens.UseAsync(db, tokens, clock, c.Token, EmailTokens.Verify, ct);
        await db.MarkEmailVerifiedAsync(userId, clock.UtcNow, ct);
        return true;
    }
}
