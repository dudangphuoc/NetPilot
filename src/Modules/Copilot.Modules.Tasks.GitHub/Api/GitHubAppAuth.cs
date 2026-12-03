using System.Collections.Concurrent;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed class GitHubAppAuth(GitHubClient client, AppSecretStore secrets, IClock clock)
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

    public async Task<string> AppNameAsync(IReadSession db, CancellationToken ct)
    {
        var jwt = await JwtAsync(db, ct);
        return await GitHubCall.RunAsync(() => client.AppNameAsync(jwt, ct));
    }

    private async Task<string> JwtAsync(IReadSession db, CancellationToken ct)
    {
        var app = await secrets.RequireAsync(db, ct);
        return GitHubJwt.Create(app.AppId, app.PrivateKeyPem, clock.UtcNow);
    }

    public void Forget() => _tokens.Clear();
}
