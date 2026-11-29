using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Sessions;

[Access(AccessKind.Authenticated)]
public sealed record LogoutCommand : ICommand<bool>;

public sealed class LogoutCommandHandler(IWriteSession db, IClock clock, ICurrentUser user) : ICommandHandler<LogoutCommand, bool>
{
    public async ValueTask<bool> Handle(LogoutCommand c, CancellationToken ct) =>
        user.SessionId is { } id && await db.RevokeSessionAsync(id, clock.UtcNow, ct) == 1;
}
