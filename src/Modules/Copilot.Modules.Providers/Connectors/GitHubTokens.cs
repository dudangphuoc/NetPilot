using System.Text;
using System.Text.Json;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>A GitHub App user token pair as stored (sealed) in llm.connections.secret. Tokens of apps without
/// expiration have no refresh token and no expiry.</summary>
public sealed record GitHubTokens(string AccessToken, string? RefreshToken, DateTimeOffset? ExpiresAt, DateTimeOffset? RefreshExpiresAt)
{
    public bool ExpiresBefore(DateTimeOffset moment) => ExpiresAt is { } e && e <= moment;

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

    public static GitHubTokens Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new(root.GetProperty("access_token").GetString()!, Str(root, "refresh_token"), Time(root, "expires_at"), Time(root, "refresh_expires_at"));
    }

    /// <summary>The token response of GitHub's OAuth endpoint (expires_in seconds from now).</summary>
    public static GitHubTokens FromResponse(JsonElement root, DateTimeOffset now) => new(
        root.GetProperty("access_token").GetString()!, Str(root, "refresh_token"),
        Seconds(root, "expires_in") is { } e ? now.AddSeconds(e) : null, Seconds(root, "refresh_token_expires_in") is { } r ? now.AddSeconds(r) : null);

    private static string? Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static DateTimeOffset? Time(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetDateTimeOffset() : null;

    private static long? Seconds(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : null;

    public override string ToString() => $"GitHubTokens(expires {ExpiresAt:O})";
}
