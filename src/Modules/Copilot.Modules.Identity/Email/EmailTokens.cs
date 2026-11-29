using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Email;

public static class EmailTokens
{
    public const string Verify = "verify";
    public const string Reset = "reset";

    public static readonly TimeSpan Throttle = TimeSpan.FromMinutes(2);

    public static async Task<string> IssueAsync(IWriteSession db, TokenService tokens, IClock clock, Guid userId, string purpose, CancellationToken ct)
    {
        var token = TokenService.New(purpose == Reset ? "cpr_" : "cpv_");
        var now = clock.UtcNow;
        await db.InsertEmailTokenAsync(tokens.Hash(token), userId, purpose, now, now + (purpose == Reset ? TimeSpan.FromHours(1) : TimeSpan.FromHours(24)), ct);
        return token;
    }

    public static Task<bool> IssuedRecentlyAsync(IReadSession db, IClock clock, Guid userId, string purpose, CancellationToken ct) =>
        db.EmailTokenIssuedSinceAsync(userId, purpose, clock.UtcNow - Throttle, ct);

    public static async Task<Guid> UseAsync(IWriteSession db, TokenService tokens, IClock clock, string token, string purpose, CancellationToken ct) =>
        await db.UseEmailTokenAsync(tokens.Hash(token.Trim()), purpose, clock.UtcNow, ct)
        ?? throw new Cqrs.ForbiddenException("IAM_TOKEN_INVALID", "This link is invalid, expired or already used");
}
