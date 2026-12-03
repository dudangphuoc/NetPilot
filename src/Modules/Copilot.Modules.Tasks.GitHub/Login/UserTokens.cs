using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.GitHub.Login;

public sealed class UserTokens(SecretBox box, IClock clock, GitHubDeviceFlow flow, AppSecretStore secrets, IServiceScopeFactory scopes)
{
    public async Task<(string Token, string Login)> RequireAsync(IReadSession db, Guid workspaceId, Guid userId, CancellationToken ct)
    {
        var row = await db.GetUserTokenAsync(workspaceId, userId, ct) ?? throw NotConnected();
        var tokens = Open(row, userId);
        return Fresh(tokens) ? (tokens.AccessToken, row.Login) : await RefreshAsync(workspaceId, userId, ct);
    }

    public Task SaveAsync(IWriteSession db, Guid workspaceId, Guid userId, string login, GitHubUserTokens tokens, CancellationToken ct) =>
        db.UpsertUserTokenAsync(workspaceId, userId, login, box.Seal(tokens.ToJson(), userId), box.CurrentVersion, clock.UtcNow, ct);

    private async Task<(string Token, string Login)> RefreshAsync(Guid workspaceId, Guid userId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        try
        {
            var row = await db.LockUserTokenAsync(workspaceId, userId, ct) ?? throw NotConnected();
            var tokens = Open(row, userId);
            if (!Fresh(tokens))
            {
                var now = clock.UtcNow;
                var app = await secrets.FindAsync(db, workspaceId, ct);
                if (tokens.RefreshToken is null || app is not { Available: true, ClientSecret: { } client } || tokens.RefreshExpiresAt is { } r && r <= now)
                    throw new PreconditionException("TASKS_GITHUB_USER_EXPIRED", "Your GitHub sign-in expired: connect GitHub again");
                tokens = await GitHubCall.RunAsync(() => flow.RefreshAsync(tokens, app.ClientId, client, now, ct));
                await SaveAsync(db, workspaceId, userId, row.Login, tokens, ct);
            }
            await db.CommitAsync(ct);
            return (tokens.AccessToken, row.Login);
        }
        catch
        {
            await db.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private GitHubUserTokens Open(UserTokenRow row, Guid userId) => GitHubUserTokens.Parse(box.Open(row.Tokens, row.KeyVersion, userId));

    private bool Fresh(GitHubUserTokens tokens) => tokens.ExpiresAt is not { } expires || expires > clock.UtcNow.AddMinutes(1);

    private static PreconditionException NotConnected() =>
        new("TASKS_GITHUB_USER_NOT_CONNECTED", "Connect your GitHub account to this project first (project settings, GitHub sign-in)");
}
