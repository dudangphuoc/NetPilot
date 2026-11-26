using Copilot.Data;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>A usable access token for a connector connection: refreshed two minutes before expiry and written back
/// (sealed) so every node sees the new pair; the rotation also drops cached chat clients.</summary>
public sealed class GitHubTokenSource(IServiceScopeFactory scopes, GitHubDeviceFlow flow, SecretBox box, IClock clock)
{
    private readonly SemaphoreSlim _refresh = new(1, 1);

    public async Task<GitHubTokens> FreshAsync(Guid connectionId, GitHubTokens tokens, CancellationToken ct)
    {
        if (!tokens.ExpiresBefore(clock.UtcNow.AddMinutes(2))) return tokens;
        await _refresh.WaitAsync(ct);
        try
        {
            var fresh = await flow.RefreshAsync(tokens, clock.UtcNow, ct);
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
            await db.RotateConnectionKeyAsync(connectionId, box.Seal(fresh.ToJson(), connectionId), box.CurrentVersion,
                (await db.GetConnectionAsync(connectionId, ct))?.KeyHint ?? "@github", clock.UtcNow, ct);
            return fresh;
        }
        finally { _refresh.Release(); }
    }
}
