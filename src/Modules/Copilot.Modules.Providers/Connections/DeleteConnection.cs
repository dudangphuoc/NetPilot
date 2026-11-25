using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Remove a connection (soft delete); calls stop using it immediately.</summary>
[Access(AccessKind.Authenticated)]
public sealed record DeleteConnectionCommand(Guid ConnectionId) : ICommand<bool>;

/// <summary>Handles <see cref="DeleteConnectionCommand"/>.</summary>
public sealed class DeleteConnectionCommandHandler(IWriteSession db, IClock clock, ConnectionAccess access) : ICommandHandler<DeleteConnectionCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteConnectionCommand c, CancellationToken ct)
    {
        await access.RequireManageAsync(c.ConnectionId, ct);
        return await db.DeleteConnectionAsync(c.ConnectionId, clock.UtcNow, ct) == 1;
    }
}
