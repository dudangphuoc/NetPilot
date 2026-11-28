using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Move a connection between instance, a workspace and the caller (C-49). The caller must manage it where it
/// is and be allowed to create one where it goes; key, models, prices and usage stay with it.</summary>
[Access(AccessKind.Authenticated)]
public sealed record TransferConnectionCommand(Guid ConnectionId, OwnerKind Owner, Guid? WorkspaceId) : ICommand<bool>;

/// <summary>Handles <see cref="TransferConnectionCommand"/>.</summary>
public sealed class TransferConnectionCommandHandler(IWriteSession db, ICurrentUser user, ConnectionAccess access) : ICommandHandler<TransferConnectionCommand, bool>
{
    public async ValueTask<bool> Handle(TransferConnectionCommand c, CancellationToken ct)
    {
        var row = await access.RequireManageAsync(c.ConnectionId, ct);
        if (row.ProviderType == ProviderType.GithubCopilot && c.Owner != OwnerKind.User)
            throw new ConflictException("CONNECTOR_PERSONAL", "A GitHub Copilot connection belongs to the person who signed in");
        await access.RequireCreateAsync(c.Owner, c.WorkspaceId, ct);
        var workspace = c.Owner == OwnerKind.Workspace ? c.WorkspaceId : null;
        var owner = c.Owner == OwnerKind.User ? user.RequireUser() : (Guid?)null;
        if (row.OwnerKind == c.Owner && row.WorkspaceId == workspace && row.UserId == owner) return true;
        return await db.TransferConnectionAsync(c.ConnectionId, c.Owner, workspace, owner, ct) == 1;
    }
}
