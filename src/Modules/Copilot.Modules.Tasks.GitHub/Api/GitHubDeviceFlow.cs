using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed class GitHubDeviceFlow(GitHubHttp http)
{
    public async Task<GitHubDeviceCode> StartAsync(string clientId, CancellationToken ct)
    {
        using var doc = await http.PostFormAsync("login/device/code", [new("client_id", clientId)], ct);
        var r = doc.RootElement;
        return new(GitHubJson.Str(r, "device_code") ?? "", GitHubJson.Str(r, "user_code") ?? "", GitHubJson.Str(r, "verification_uri") ?? "",
            (int)(GitHubJson.Long(r, "interval") ?? 5), (int)(GitHubJson.Long(r, "expires_in") ?? 900));
    }

    public async Task<GitHubDevicePoll> PollAsync(string clientId, string deviceCode, DateTimeOffset now, CancellationToken ct)
    {
        using var doc = await http.PostFormAsync("login/oauth/access_token", [new("client_id", clientId), new("device_code", deviceCode),
            new("grant_type", "urn:ietf:params:oauth:grant-type:device_code")], ct);
        var r = doc.RootElement;
        if (GitHubJson.Str(r, "access_token") is not null) return new("Tokens", GitHubUserTokens.FromResponse(r, now));
        return new(GitHubJson.Str(r, "error") switch
        {
            "authorization_pending" => "Pending",
            "slow_down" => "SlowDown",
            "access_denied" => "Denied",
            "expired_token" => "Expired",
            var other => throw new UnavailableException("TASKS_GITHUB_LOGIN", $"GitHub device flow: {other ?? "no token and no error"}"),
        }, null);
    }

    public async Task<GitHubUserTokens> RefreshAsync(GitHubUserTokens tokens, string clientId, string clientSecret, DateTimeOffset now, CancellationToken ct)
    {
        using var doc = await http.PostFormAsync("login/oauth/access_token", [new("client_id", clientId), new("client_secret", clientSecret),
            new("grant_type", "refresh_token"), new("refresh_token", tokens.RefreshToken ?? "")], ct);
        if (GitHubJson.Str(doc.RootElement, "access_token") is null)
            throw new PreconditionException("TASKS_GITHUB_USER_EXPIRED", "GitHub refused to refresh the sign-in: connect GitHub again");
        return GitHubUserTokens.FromResponse(doc.RootElement, now);
    }
}
