using System.Collections.Concurrent;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed class GitHubAppAuth(GitHubClient client, AppSecretStore secrets, GitHubAppOptions options, IClock clock)
{
    private static readonly TimeSpan Margin = TimeSpan.FromMinutes(5);
    private readonly ConcurrentDictionary<long, (string Token, DateTimeOffset ExpiresAt)> _tokens = new();

    public async Task<string> InstallationTokenAsync(IReadSession db, long installationId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        if (_tokens.TryGetValue(installationId, out var cached) && cached.ExpiresAt - Margin > now) return cached.Token;
        var jwt = await JwtAsync(db, ct);
        var fresh = await GitHubCall.RunAsync(() => client.InstallationTokenAsync(jwt, installationId, ct));
        _tokens[installationId] = fresh;
        return fresh.Token;
    }

    public async Task<long?> RepoInstallationAsync(IReadSession db, string owner, string name, CancellationToken ct)
    {
        var jwt = await JwtAsync(db, ct);
        try { return await GitHubCall.RunAsync(() => client.RepoInstallationAsync(jwt, owner, name, ct)); }
        catch (NotFoundException) { return null; }
    }

    private async Task<string> JwtAsync(IReadSession db, CancellationToken ct)
    {
        if (!options.Available)
            throw new PreconditionException("TASKS_GITHUB_APP_NOT_CONFIGURED", "TasksGitHub:AppId and TasksGitHub:ClientId are not set on this server");
        var app = await secrets.RequireAsync(db, ct);
        return GitHubJwt.Create(options.AppId, app.PrivateKeyPem, clock.UtcNow);
    }

    public void Forget() => _tokens.Clear();
}
