using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Keys;

/// <summary>Resolves "Bearer cpk_…" into the current user; unknown or revoked tokens leave the request
/// anonymous.</summary>
public sealed class ApiKeyAuthenticator(IReadSession read, IWriteSession write, TokenService tokens, CurrentUser user, IClock clock)
{
    public async ValueTask<bool> AuthenticateAsync(string? authorization, CancellationToken ct)
    {
        if (authorization is null || !authorization.StartsWith("Bearer cpk_", StringComparison.Ordinal)) return false;
        var principal = await read.FindApiKeyPrincipalAsync(tokens.Hash(authorization[7..].Trim()), ct);
        await read.ReleaseAsync(ct);
        if (principal is null) return false;
        user.SignIn(principal.UserId, principal.IsInstanceAdmin, principal.KeyWorkspaceId);
        await write.TouchApiKeyAsync(principal.KeyId, clock.UtcNow, ct);
        await write.ReleaseAsync(ct);
        return true;
    }
}
