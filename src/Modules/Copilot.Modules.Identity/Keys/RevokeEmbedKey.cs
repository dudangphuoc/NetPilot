using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Keys;

/// <summary>Revoke an embed key of a workspace.</summary>
[RequiresPermission("embed.manage")]
public sealed record RevokeEmbedKeyCommand(Guid WorkspaceId, Guid KeyId) : ICommand<bool>;

/// <summary>Handles <see cref="RevokeEmbedKeyCommand"/>.</summary>
public sealed class RevokeEmbedKeyCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<RevokeEmbedKeyCommand, bool>
{
    public async ValueTask<bool> Handle(RevokeEmbedKeyCommand c, CancellationToken ct) =>
        await db.RevokeEmbedKeyAsync(c.KeyId, c.WorkspaceId, clock.UtcNow, ct) == 1
            ? true
            : throw new NotFoundException("IAM_KEY_NOT_FOUND", "No active embed key with this id");
}
