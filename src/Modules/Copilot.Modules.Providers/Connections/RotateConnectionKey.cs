using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Replace a connection's key; the next call uses the new key (client cache keyed by rotated_at).</summary>
[Access(AccessKind.Authenticated)]
public sealed record RotateConnectionKeyCommand(Guid ConnectionId, string ApiKey) : ICommand<bool>;

/// <summary>Handles <see cref="RotateConnectionKeyCommand"/>.</summary>
public sealed class RotateConnectionKeyCommandHandler(IWriteSession db, IClock clock, ConnectionAccess access, SecretBox box) : ICommandHandler<RotateConnectionKeyCommand, bool>
{
    public async ValueTask<bool> Handle(RotateConnectionKeyCommand c, CancellationToken ct)
    {
        ProviderRules.RequireKey(c.ApiKey);
        if ((await access.RequireManageAsync(c.ConnectionId, ct)).ProviderType == ProviderType.GithubCopilot)
            throw new ConflictException("CONNECTOR_RECONNECT", "Connect GitHub Copilot again instead of setting a key");
        return await db.RotateConnectionKeyAsync(c.ConnectionId, box.Seal(c.ApiKey, c.ConnectionId), box.CurrentVersion, ProviderRules.Hint(c.ApiKey), clock.UtcNow, ct) == 1;
    }
}
