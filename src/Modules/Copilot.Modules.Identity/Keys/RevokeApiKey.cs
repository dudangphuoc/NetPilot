using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Keys;

/// <summary>Revoke one of the caller's API keys; effective on the next request.</summary>
[Access(AccessKind.Authenticated)]
public sealed record RevokeApiKeyCommand(Guid KeyId) : ICommand<bool>;

/// <summary>Handles <see cref="RevokeApiKeyCommand"/>.</summary>
public sealed class RevokeApiKeyCommandHandler(IWriteSession db, IClock clock, ICurrentUser user) : ICommandHandler<RevokeApiKeyCommand, bool>
{
    public async ValueTask<bool> Handle(RevokeApiKeyCommand c, CancellationToken ct) =>
        await db.RevokeApiKeyAsync(c.KeyId, user.RequireUser(), clock.UtcNow, ct) == 1
            ? true
            : throw new NotFoundException("IAM_KEY_NOT_FOUND", "No active key with this id");
}
