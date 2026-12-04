using System.Collections.Concurrent;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed class GitHubAppAuth(GitHubClient client, AppSecretStore secrets, IClock clock)
{
    private static readonly TimeSpan Margin = TimeSpan.FromMinutes(5);
    private readonly ConcurrentDictionary<(Guid Workspace, long Installation), (string Token, DateTimeOffset ExpiresAt)> _tokens = new();

    public async Task<string> InstallationTokenAsync(IReadSession db, Guid workspaceId, long installationId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        if (_tokens.TryGetValue((workspaceId, installationId), out var cached) && cached.ExpiresAt - Margin > now) return cached.Token;
        var jwt = await JwtAsync(db, workspaceId, ct);
        var fresh = await GitHubCall.RunAsync(() => client.InstallationTokenAsync(jwt, installationId, ct));
        _tokens[(workspaceId, installationId)] = fresh;
        return fresh.Token;
    }

    public async Task<long?> RepoInstallationAsync(IReadSession db, Guid workspaceId, string owner, string name, CancellationToken ct)
    {
        var jwt = await JwtAsync(db, workspaceId, ct);
        try { return await GitHubCall.RunAsync(() => client.RepoInstallationAsync(jwt, owner, name, ct)); }
        catch (NotFoundException) { return null; }
    }

    public async Task<string> AppNameAsync(IReadSession db, Guid workspaceId, CancellationToken ct)
    {
        var jwt = await JwtAsync(db, workspaceId, ct);
        return await GitHubCall.RunAsync(() => client.AppNameAsync(jwt, ct));
    }

    private async Task<string> JwtAsync(IReadSession db, Guid workspaceId, CancellationToken ct)
    {
        var app = await secrets.RequireAsync(db, workspaceId, ct);
        return GitHubJwt.Create(app.AppId, app.PrivateKeyPem, clock.UtcNow);
    }

    public void ForgetAll() => _tokens.Clear();

    public void Forget(Guid workspaceId)
    {
        foreach (var key in _tokens.Keys.Where(k => k.Workspace == workspaceId)) _tokens.TryRemove(key, out _);
    }
}
