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
        if (!options.Available)
            throw new PreconditionException("TASKS_GITHUB_APP_NOT_CONFIGURED", "TasksGitHub:AppId and TasksGitHub:ClientId are not set on this server");
        var app = await secrets.RequireAsync(db, ct);
        var fresh = await GitHubCall.RunAsync(() => client.InstallationTokenAsync(GitHubJwt.Create(options.AppId, app.PrivateKeyPem, now), installationId, ct));
        _tokens[installationId] = fresh;
        return fresh.Token;
    }

    public void Forget() => _tokens.Clear();
}
