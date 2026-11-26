using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Profile;

/// <summary>Sign out one of the caller's devices.</summary>
[Access(AccessKind.Authenticated)]
public sealed record RevokeMySessionCommand(Guid SessionId) : ICommand<bool>;

/// <summary>Handles <see cref="RevokeMySessionCommand"/>.</summary>
public sealed class RevokeMySessionCommandHandler(IWriteSession db, ICurrentUser user, IClock clock) : ICommandHandler<RevokeMySessionCommand, bool>
{
    public async ValueTask<bool> Handle(RevokeMySessionCommand c, CancellationToken ct) =>
        await db.RevokeUserSessionAsync(c.SessionId, user.RequireUser(), clock.UtcNow, ct) == 1 ? true : throw new NotFoundException("IAM_SESSION_NOT_FOUND", "No such session");
}
