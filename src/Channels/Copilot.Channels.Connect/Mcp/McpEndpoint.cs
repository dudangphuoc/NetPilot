using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Mcp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Channels.Connect.Mcp;

/// <summary>/mcp (C-37): MCP Streamable HTTP with a personal API key; optional X-Copilot-Workspace header;
/// Mcp-Session-Id is the session run's id. GET (server stream) → 405.</summary>
public static class McpEndpoint
{
    public const string SessionHeader = "Mcp-Session-Id";

    public static void MapMcp(this WebApplication app)
    {
        app.MapPost("/mcp", PostAsync);
        app.MapGet("/mcp", NotAllowed);
        app.MapDelete("/mcp", DeleteAsync);
    }

    private static async Task PostAsync(HttpContext http)
    {
        if (!Signed(http)) { Unauthorized(http); return; }
        JsonNode? parsed;
        try { parsed = await JsonNode.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted); }
        catch (JsonException) { await WriteAsync(http, McpRpc.Error(null, -32700, "Parse error")); return; }
        if (parsed is not JsonObject message) { await WriteAsync(http, McpRpc.Error(null, -32600, "Invalid Request: send one JSON-RPC object (no batches)")); return; }
        var sessions = http.RequestServices.GetRequiredService<McpSessions>();
        McpRpc.Reply reply;
        try
        {
            var workspace = await sessions.WorkspaceAsync(Workspace(http), http.RequestAborted);
            reply = await McpRpc.DispatchAsync(message, sessions, Session(http), workspace, http.RequestAborted);
        }
        catch (NotFoundException e) when (e.Reason == "MCP_SESSION_NOT_FOUND") { http.Response.StatusCode = StatusCodes.Status404NotFound; return; }
        catch (AppException e) { reply = new(McpRpc.Error(message["id"], -32602, $"{e.Reason}: {e.Message}")); }
        if (reply.SessionId is { } created) http.Response.Headers[SessionHeader] = created;
        if (reply.Body is null) { http.Response.StatusCode = StatusCodes.Status202Accepted; return; }
        await WriteAsync(http, reply.Body);
    }

    private static Task NotAllowed(HttpContext http)
    {
        http.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
        return Task.CompletedTask;
    }

    private static async Task DeleteAsync(HttpContext http)
    {
        if (!Signed(http)) { Unauthorized(http); return; }
        if (Session(http) is not { } session) { http.Response.StatusCode = StatusCodes.Status400BadRequest; return; }
        var sessions = http.RequestServices.GetRequiredService<McpSessions>();
        try { await sessions.EndAsync(session, await sessions.WorkspaceAsync(Workspace(http), http.RequestAborted), http.RequestAborted); }
        catch (NotFoundException) { http.Response.StatusCode = StatusCodes.Status404NotFound; return; }
        catch (ForbiddenException) { http.Response.StatusCode = StatusCodes.Status403Forbidden; return; }
        http.Response.StatusCode = StatusCodes.Status200OK;
    }

    private static bool Signed(HttpContext http) => http.RequestServices.GetRequiredService<ICurrentUser>().UserId is not null;

    private static void Unauthorized(HttpContext http)
    {
        http.Response.StatusCode = StatusCodes.Status401Unauthorized;
        http.Response.Headers.WWWAuthenticate = "Bearer realm=\"copilot\", error=\"invalid_token\", error_description=\"Personal API key (cpk_...) required\"";
    }

    private static string? Session(HttpContext http) => http.Request.Headers[SessionHeader].ToString() is { Length: > 0 } s ? s : null;

    private static Guid? Workspace(HttpContext http) =>
        Guid.TryParse(http.Request.Headers["X-Copilot-Workspace"].ToString(), out var ws) ? ws : null;

    /// <summary>Plain JSON (no \u0022 escapes inside tool text); the body is JSON, never HTML.</summary>
    private static readonly JsonSerializerOptions Output = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static async Task WriteAsync(HttpContext http, JsonObject body)
    {
        http.Response.ContentType = "application/json";
        await http.Response.WriteAsync(body.ToJsonString(Output), Encoding.UTF8, http.RequestAborted);
    }
}
