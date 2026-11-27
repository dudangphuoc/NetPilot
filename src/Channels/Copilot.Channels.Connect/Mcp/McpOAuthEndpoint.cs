using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Identity.OAuth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Channels.Connect.Mcp;

/// <summary>MCP-07 (C-37): OAuth 2.1 discovery, dynamic client registration, authorize (consent at /chat/connect) and
/// token (code + PKCE → personal API key), so Claude Desktop and others connect by URL without pasting a key.</summary>
public static class McpOAuthEndpoint
{
    public static void MapMcpOAuth(this WebApplication app)
    {
        app.MapGet("/.well-known/oauth-protected-resource", Resource);
        app.MapGet("/.well-known/oauth-protected-resource/mcp", Resource);
        app.MapGet("/.well-known/oauth-authorization-server", Server);
        app.MapGet("/.well-known/oauth-authorization-server/mcp", Server);
        app.MapPost("/oauth/register", RegisterAsync);
        app.MapGet("/oauth/authorize", (RequestDelegate)(http => Authorize(http).ExecuteAsync(http)));
        app.MapPost("/oauth/token", TokenAsync);
    }

    public static string Base(HttpContext http) => $"{http.Request.Scheme}://{http.Request.Host}";

    public static string ResourceMetadataUrl(HttpContext http) => Base(http) + "/.well-known/oauth-protected-resource";

    private static Task Resource(HttpContext http) => WriteAsync(http, 200, new JsonObject
    {
        ["resource"] = Base(http) + "/mcp",
        ["authorization_servers"] = new JsonArray(Base(http)),
        ["bearer_methods_supported"] = new JsonArray("header"),
        ["resource_name"] = "Copilot",
    });

    private static Task Server(HttpContext http) => WriteAsync(http, 200, new JsonObject
    {
        ["issuer"] = Base(http),
        ["authorization_endpoint"] = Base(http) + "/oauth/authorize",
        ["token_endpoint"] = Base(http) + "/oauth/token",
        ["registration_endpoint"] = Base(http) + "/oauth/register",
        ["response_types_supported"] = new JsonArray("code"),
        ["grant_types_supported"] = new JsonArray("authorization_code"),
        ["code_challenge_methods_supported"] = new JsonArray("S256"),
        ["token_endpoint_auth_methods_supported"] = new JsonArray("none"),
        ["scopes_supported"] = new JsonArray("mcp"),
    });

    private static async Task RegisterAsync(HttpContext http)
    {
        JsonObject? body;
        try { body = await JsonNode.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted) as JsonObject; }
        catch (JsonException) { body = null; }
        var uris = (body?["redirect_uris"] as JsonArray)?.Select(u => u is JsonValue v && v.TryGetValue<string>(out var s) ? s : "").ToList() ?? [];
        var name = body?["client_name"] is JsonValue n && n.TryGetValue<string>(out var cn) ? cn : "MCP client";
        try
        {
            var id = http.RequestServices.GetRequiredService<McpOAuth>().Register(name, uris);
            await WriteAsync(http, 201, new JsonObject
            {
                ["client_id"] = id, ["client_name"] = name, ["redirect_uris"] = new JsonArray([.. uris.Select(u => (JsonNode?)JsonValue.Create(u))]),
                ["grant_types"] = new JsonArray("authorization_code"), ["response_types"] = new JsonArray("code"), ["token_endpoint_auth_method"] = "none",
            });
        }
        catch (ValidationException) { await OAuthErrorAsync(http, "invalid_redirect_uri", "redirect_uris: 1–5 https or loopback http URLs"); }
    }

    /// <summary>Checks the request, then hands it to the Chat consent page (api.&lt;d&gt; → &lt;d&gt;, where the user
    /// is signed in).</summary>
    private static IResult Authorize(HttpContext http)
    {
        var q = http.Request.Query;
        var client = http.RequestServices.GetRequiredService<McpOAuth>().Client(q["client_id"].ToString());
        var redirect = q["redirect_uri"].ToString();
        if (client is null || !client.RedirectUris.Contains(redirect))
            return Results.BadRequest("Unknown client_id or redirect_uri not registered");
        if (q["response_type"] != "code" || q["code_challenge_method"] != "S256" || q["code_challenge"].ToString().Length < 43)
            return Results.Redirect($"{redirect}{(redirect.Contains('?') ? '&' : '?')}error=invalid_request&state={Uri.EscapeDataString(q["state"].ToString())}");
        var host = http.Request.Host.Value ?? "";
        var app = host.StartsWith("api.", StringComparison.OrdinalIgnoreCase) ? $"{http.Request.Scheme}://{host[4..]}" : "";
        return Results.Redirect(app + "/chat/connect" + http.Request.QueryString);
    }

    private static async Task TokenAsync(HttpContext http)
    {
        if (!http.Request.HasFormContentType) { await OAuthErrorAsync(http, "invalid_request", "form body required"); return; }
        var f = await http.Request.ReadFormAsync(http.RequestAborted);
        if (f["grant_type"] != "authorization_code") { await OAuthErrorAsync(http, "unsupported_grant_type", "authorization_code only"); return; }
        try
        {
            var token = await http.RequestServices.GetRequiredService<IMediator>().Send(new ExchangeMcpCodeCommand(f["code"].ToString(), f["code_verifier"].ToString(),
                f["client_id"].ToString(), f["redirect_uri"].ToString()), http.RequestAborted);
            http.Response.Headers.CacheControl = "no-store";
            await WriteAsync(http, 200, new JsonObject { ["access_token"] = token, ["token_type"] = "Bearer", ["scope"] = "mcp" });
        }
        catch (ValidationException) { await OAuthErrorAsync(http, "invalid_grant", "code invalid, expired or already used"); }
    }

    private static Task OAuthErrorAsync(HttpContext http, string error, string description) =>
        WriteAsync(http, 400, new JsonObject { ["error"] = error, ["error_description"] = description });

    private static async Task WriteAsync(HttpContext http, int status, JsonObject body)
    {
        http.Response.StatusCode = status;
        http.Response.ContentType = "application/json";
        await http.Response.WriteAsync(body.ToJsonString(), Encoding.UTF8, http.RequestAborted);
    }
}
