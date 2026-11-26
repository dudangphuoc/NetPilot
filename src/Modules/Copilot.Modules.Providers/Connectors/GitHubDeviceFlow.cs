using System.Net.Http.Headers;
using System.Text.Json;
using Copilot.Harness;
using Copilot.Modules.Providers.Runtime;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>GitHub's OAuth device flow and token refresh for the instance's GitHub App (no public callback needed,
/// fits a self-hosted server behind NAT). Calls go through ProviderHttp so scenarios run offline.</summary>
public sealed class GitHubDeviceFlow(ProviderHttp http, GitHubOptions options)
{
    private readonly HttpClient _client = http.Create(TimeSpan.FromSeconds(30));

    public sealed record DeviceCode(string Code, string UserCode, string VerificationUri, int IntervalSeconds, int ExpiresInSeconds);

    /// <summary>Pending / SlowDown / Denied / Expired, or Tokens when the user approved.</summary>
    public sealed record PollResult(string Outcome, GitHubTokens? Tokens);

    public async Task<DeviceCode> StartAsync(CancellationToken ct)
    {
        using var doc = await PostAsync("login/device/code", [new("client_id", options.ClientId)], ct);
        var r = doc.RootElement;
        return new(r.GetProperty("device_code").GetString()!, r.GetProperty("user_code").GetString()!, r.GetProperty("verification_uri").GetString()!,
            r.TryGetProperty("interval", out var i) ? i.GetInt32() : 5, r.TryGetProperty("expires_in", out var e) ? e.GetInt32() : 900);
    }

    public async Task<PollResult> PollAsync(string deviceCode, DateTimeOffset now, CancellationToken ct)
    {
        using var doc = await PostAsync("login/oauth/access_token", [new("client_id", options.ClientId), new("device_code", deviceCode),
            new("grant_type", "urn:ietf:params:oauth:grant-type:device_code")], ct);
        var r = doc.RootElement;
        if (r.TryGetProperty("access_token", out _)) return new("Tokens", GitHubTokens.FromResponse(r, now));
        return new(r.TryGetProperty("error", out var err) ? err.GetString() switch
        {
            "authorization_pending" => "Pending",
            "slow_down" => "SlowDown",
            "access_denied" => "Denied",
            "expired_token" => "Expired",
            var other => throw new ProviderException(ProviderCodes.BadResponse, $"GitHub device flow: {other}"),
        } : throw new ProviderException(ProviderCodes.BadResponse, "GitHub device flow: no token and no error"), null);
    }

    /// <summary>New token pair; needs the app's client secret (GitHub requires it to refresh).</summary>
    public async Task<GitHubTokens> RefreshAsync(GitHubTokens tokens, DateTimeOffset now, CancellationToken ct)
    {
        if (tokens.RefreshToken is null || options.ClientSecret is null || tokens.RefreshExpiresAt is { } r && r <= now)
            throw new ProviderException(ProviderCodes.KeyInvalid, "The GitHub sign-in expired: connect GitHub Copilot again");
        using var doc = await PostAsync("login/oauth/access_token", [new("client_id", options.ClientId), new("client_secret", options.ClientSecret),
            new("grant_type", "refresh_token"), new("refresh_token", tokens.RefreshToken)], ct);
        if (!doc.RootElement.TryGetProperty("access_token", out _))
            throw new ProviderException(ProviderCodes.KeyInvalid, "GitHub refused to refresh the sign-in: connect GitHub Copilot again");
        return GitHubTokens.FromResponse(doc.RootElement, now);
    }

    /// <summary>The GitHub login of the token's user (shown as the connection hint).</summary>
    public async Task<string> AccountAsync(string accessToken, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(options.ApiUrl, "user"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.UserAgent.ParseAdd("copilot-harness");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw await ProviderErrors.FromResponseAsync(response, ct);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        return doc.RootElement.GetProperty("login").GetString() ?? "github";
    }

    private async Task<JsonDocument> PostAsync(string path, KeyValuePair<string, string>[] form, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(options.BaseUrl, path)) { Content = new FormUrlEncodedContent(form) };
        request.Headers.Accept.ParseAdd("application/json");
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw await ProviderErrors.FromResponseAsync(response, ct);
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
    }
}
