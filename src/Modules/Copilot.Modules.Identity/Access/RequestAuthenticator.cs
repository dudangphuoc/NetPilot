using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Sessions;
using Copilot.Security;

namespace Copilot.Modules.Identity.Access;

/// <summary>Signs a request in from "Bearer cpk_…" (API key) or the session cookie; unknown, revoked or expired
/// credentials leave it anonymous. The cookie is ignored on cross-origin requests (CSRF).</summary>
public sealed class RequestAuthenticator(IReadSession read, IWriteSession write, TokenService tokens, CurrentUser user, IClock clock)
{
    public async ValueTask<bool> AuthenticateAsync(RequestCredentials credentials, CancellationToken ct)
    {
        var ok = credentials.Authorization is { } auth && auth.StartsWith("Bearer cpk_", StringComparison.Ordinal)
            ? await ApiKeyAsync(auth[7..].Trim(), ct)
            : credentials.SessionCookie is { Length: > 0 } cookie && credentials.SameOrigin && await SessionAsync(cookie, ct);
        await read.ReleaseAsync(ct);
        await write.ReleaseAsync(ct);
        return ok;
    }

    private async ValueTask<bool> ApiKeyAsync(string token, CancellationToken ct)
    {
        var principal = await read.FindApiKeyPrincipalAsync(tokens.Hash(token), ct);
        if (principal is null) return false;
        user.SignIn(principal.UserId, principal.IsInstanceAdmin, principal.KeyWorkspaceId);
        await write.TouchApiKeyAsync(principal.KeyId, clock.UtcNow, ct);
        return true;
    }

    private async ValueTask<bool> SessionAsync(string token, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var principal = await read.FindSessionPrincipalAsync(tokens.Hash(token), now, now - SessionPolicy.Idle, ct);
        if (principal is null) return false;
        user.SignIn(principal.UserId, principal.IsInstanceAdmin, null, principal.SessionId);
        if (now - principal.LastSeenAt > SessionPolicy.TouchEvery) await write.TouchSessionAsync(principal.SessionId, now, ct);
        return true;
    }
}
