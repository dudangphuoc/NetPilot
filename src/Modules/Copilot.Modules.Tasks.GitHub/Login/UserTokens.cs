using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Login;

public sealed class UserTokens(SecretBox box, IClock clock, GitHubDeviceFlow flow, AppSecretStore secrets)
{
    public async Task<(string Token, string Login)> RequireAsync(IWriteSession db, Guid userId, CancellationToken ct)
    {
        var row = await db.GetUserTokenAsync(userId, ct)
            ?? throw new PreconditionException("TASKS_GITHUB_USER_NOT_CONNECTED", "Connect your GitHub account first (Task page, GitHub sign-in)");
        var tokens = GitHubUserTokens.Parse(box.Open(row.Tokens, row.KeyVersion, userId));
        var now = clock.UtcNow;
        if (tokens.ExpiresAt is not { } expires || expires > now.AddMinutes(1)) return (tokens.AccessToken, row.Login);
        var client = (await secrets.FindAsync(db, ct))?.ClientSecret;
        if (tokens.RefreshToken is null || client is null || tokens.RefreshExpiresAt is { } r && r <= now)
            throw new PreconditionException("TASKS_GITHUB_USER_EXPIRED", "Your GitHub sign-in expired: connect GitHub again");
        var fresh = await GitHubCall.RunAsync(() => flow.RefreshAsync(tokens, client, now, ct));
        await SaveAsync(db, userId, row.Login, fresh, ct);
        return (fresh.AccessToken, row.Login);
    }

    public Task SaveAsync(IWriteSession db, Guid userId, string login, GitHubUserTokens tokens, CancellationToken ct) =>
        db.UpsertUserTokenAsync(userId, login, box.Seal(tokens.ToJson(), userId), box.CurrentVersion, clock.UtcNow, ct);
}
