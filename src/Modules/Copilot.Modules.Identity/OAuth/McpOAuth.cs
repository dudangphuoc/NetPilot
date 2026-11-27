using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.OAuth;

/// <summary>MCP-07: stateless OAuth 2.1 for MCP clients — client ids and codes are HMAC-signed; the access token is a
/// personal cpk_ key named after the client (revocable in Chat; its name makes each code single use).</summary>
public sealed class McpOAuth(TokenService tokens, IClock clock)
{
    public const string KeyPrefix = "MCP · ";

    public string Register(string name, IReadOnlyList<string> redirectUris)
    {
        var clean = name.Trim() is { Length: > 0 } n ? n[..Math.Min(n.Length, 40)] : "MCP client";
        if (redirectUris.Count is 0 or > 5 || redirectUris.Any(u => !IsRedirect(u)))
            throw new ValidationException(new Dictionary<string, string> { ["redirect_uris"] = "1–5 https or loopback http URLs" });
        return "mcpc_" + Sign(new JsonObject { ["n"] = clean, ["r"] = new JsonArray([.. redirectUris.Select(u => (JsonNode?)JsonValue.Create(u))]) });
    }

    public McpOAuthClient? Client(string clientId) =>
        clientId.StartsWith("mcpc_", StringComparison.Ordinal) && Verify(clientId[5..]) is { } o
            ? new McpOAuthClient(o["n"]?.GetValue<string>() ?? "", [.. (o["r"]?.AsArray() ?? []).Select(x => x?.GetValue<string>() ?? "")])
            : null;

    public string IssueCode(Guid userId, Guid? workspaceId, string clientId, string redirectUri, string codeChallenge) =>
        "mcpcode_" + Sign(new JsonObject
        {
            ["u"] = userId.ToString(), ["w"] = workspaceId?.ToString(), ["c"] = clientId, ["r"] = redirectUri, ["p"] = codeChallenge,
            ["j"] = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(6)), ["e"] = clock.UtcNow.AddMinutes(2).ToUnixTimeSeconds(),
        });

    /// <summary>Exchanges a code (PKCE S256) for a new API key; a used, expired or tampered code is
    /// invalid_grant.</summary>
    public async Task<string> ExchangeAsync(IWriteSession db, string code, string verifier, string clientId, string redirectUri, CancellationToken ct)
    {
        var g = code.StartsWith("mcpcode_", StringComparison.Ordinal) ? Grant(code[8..]) : null;
        if (g is null || g.Expires < clock.UtcNow || g.ClientId != clientId || g.RedirectUri != redirectUri || Challenge(verifier) != g.CodeChallenge
            || Client(clientId) is not { } client)
            throw new ValidationException(new Dictionary<string, string> { ["code"] = "invalid_grant" });
        var name = $"{KeyPrefix}{client.Name} · {g.Jti}";
        if ((await db.ListApiKeysAsync(g.UserId, ct)).Any(k => k.Name == name))
            throw new ValidationException(new Dictionary<string, string> { ["code"] = "invalid_grant" });
        var token = TokenService.New("cpk_");
        await db.InsertApiKeyAsync(Ids.New(), g.UserId, g.WorkspaceId, name, tokens.Hash(token), IdentityRules.Hint(token), clock.UtcNow, ct);
        return token;
    }

    public static string Challenge(string verifier) => Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    public static bool IsRedirect(string uri) =>
        Uri.TryCreate(uri, UriKind.Absolute, out var u) && u.Fragment.Length == 0
        && (u.Scheme == Uri.UriSchemeHttps || (u.Scheme == Uri.UriSchemeHttp && u.IsLoopback));

    private McpOAuthGrant? Grant(string signed) => Verify(signed) is { } o && Guid.TryParse(o["u"]?.GetValue<string>(), out var user)
        ? new McpOAuthGrant(user, Guid.TryParse(o["w"]?.GetValue<string>(), out var ws) ? ws : null, o["c"]?.GetValue<string>() ?? "",
            o["r"]?.GetValue<string>() ?? "", o["p"]?.GetValue<string>() ?? "", o["j"]?.GetValue<string>() ?? "",
            DateTimeOffset.FromUnixTimeSeconds(o["e"]?.GetValue<long>() ?? 0))
        : null;

    private string Sign(JsonObject payload)
    {
        var body = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload.ToJsonString()));
        return body + "." + tokens.Hash("mcp-oauth:" + body)[..32];
    }

    private JsonObject? Verify(string signed)
    {
        var dot = signed.LastIndexOf('.');
        if (dot <= 0) return null;
        var body = signed[..dot];
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(tokens.Hash("mcp-oauth:" + body)[..32]), Encoding.ASCII.GetBytes(signed[(dot + 1)..])))
            return null;
        try { return JsonNode.Parse(Base64Url.DecodeFromChars(body)) as JsonObject; }
        catch (Exception e) when (e is FormatException or System.Text.Json.JsonException) { return null; }
    }
}
