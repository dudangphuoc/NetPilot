using System.Text;
using System.Text.Json;

namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed record GitHubUserTokens(string AccessToken, string? RefreshToken, DateTimeOffset? ExpiresAt, DateTimeOffset? RefreshExpiresAt)
{
    public string ToJson()
    {
        using var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteString("access_token", AccessToken);
            if (RefreshToken is not null) w.WriteString("refresh_token", RefreshToken);
            if (ExpiresAt is { } e) w.WriteString("expires_at", e);
            if (RefreshExpiresAt is { } r) w.WriteString("refresh_expires_at", r);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    public static GitHubUserTokens Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new(root.GetProperty("access_token").GetString()!, GitHubJson.Str(root, "refresh_token"), GitHubJson.Time(root, "expires_at"),
            GitHubJson.Time(root, "refresh_expires_at"));
    }

    public static GitHubUserTokens FromResponse(JsonElement root, DateTimeOffset now) => new(
        root.GetProperty("access_token").GetString()!, GitHubJson.Str(root, "refresh_token"),
        GitHubJson.Long(root, "expires_in") is { } e ? now.AddSeconds(e) : null,
        GitHubJson.Long(root, "refresh_token_expires_in") is { } r ? now.AddSeconds(r) : null);

    public override string ToString() => $"GitHubUserTokens(expires {ExpiresAt:O})";
}
