using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Runs.Mcp;
using Microsoft.Extensions.AI;

namespace Copilot.Channels.Connect.Mcp;

/// <summary>MCP JSON-RPC (Streamable HTTP, one JSON response per request): initialize, ping, tools/list, tools/call.
/// Pure mapping — sessions, governance and recording live in <see cref="McpSessions"/>.</summary>
public static class McpRpc
{
    public static readonly string[] Versions = ["2025-11-25", "2025-06-18", "2025-03-26"];

    /// <summary>The response (null for a notification) and, after initialize, the new session id.</summary>
    public sealed record Reply(JsonObject? Body, string? SessionId = null);

    /// <summary>A missing / closed session throws NotFoundException (MCP_SESSION_NOT_FOUND): the endpoint answers HTTP
    /// 404 so the client starts a new session, as Streamable HTTP requires.</summary>
    public static async Task<Reply> DispatchAsync(JsonObject message, McpSessions sessions, string? sessionId, Guid? workspace, CancellationToken ct)
    {
        var id = message["id"]?.DeepClone();
        if (id is null) return new(null);
        if (Str(message["method"]) is not { } method || message["params"] is not (null or JsonObject))
            return new(Error(id, -32600, "Invalid Request: method must be a string and params an object"));
        var p = message["params"] as JsonObject;
        try
        {
            return method switch
            {
                "initialize" => Initialize(id, p),
                "ping" => new(Result(id, new JsonObject())),
                "tools/list" => new(Result(id, ToolList(await sessions.ToolsAsync(workspace, ct)))),
                "tools/call" => new(Result(id, await CallAsync(p, sessions, sessionId, workspace, ct))),
                _ => new(Error(id, -32601, $"Method not found: {method}")),
            };
        }
        catch (NotFoundException e) when (e.Reason == "MCP_SESSION_NOT_FOUND") { throw; }
        catch (AppException e) { return new(Error(id, -32602, $"{e.Reason}: {e.Message}")); }
    }

    /// <summary>A string node's value; null for a missing node or any other JSON type (never throws).</summary>
    private static string? Str(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static Reply Initialize(JsonNode id, JsonObject? p)
    {
        var asked = Str(p?["protocolVersion"]);
        var session = McpSessions.NewSession(Str((p?["clientInfo"] as JsonObject)?["name"]) ?? "client");
        return new(Result(id, new JsonObject
        {
            ["protocolVersion"] = Versions.Contains(asked) ? asked : Versions[0],
            ["capabilities"] = new JsonObject { ["tools"] = new JsonObject { ["listChanged"] = false } },
            ["serverInfo"] = new JsonObject { ["name"] = "copilot", ["version"] = "1.0.0" },
            ["instructions"] = "Copilot workspace tools (files, reports, knowledge, workspace MCP tools). Calls are governed: a denied call or one needing approval returns an error explaining why.",
        }), session);
    }

    private static JsonObject ToolList(IReadOnlyList<AIFunction> tools)
    {
        var list = new JsonArray();
        foreach (var t in tools)
        {
            var sideEffect = ToolMetadata.IsSideEffect(t);
            list.Add((JsonNode)new JsonObject
            {
                ["name"] = t.Name,
                ["description"] = t.Description,
                ["inputSchema"] = InputSchema(t.JsonSchema),
                ["annotations"] = new JsonObject { ["readOnlyHint"] = !sideEffect, ["destructiveHint"] = sideEffect },
            });
        }
        return new JsonObject { ["tools"] = list };
    }

    /// <summary>MCP needs an object schema; tools without parameters get an empty one.</summary>
    private static JsonNode InputSchema(JsonElement schema) =>
        schema.ValueKind == JsonValueKind.Object && JsonNode.Parse(schema.GetRawText()) is JsonObject o && o["type"]?.GetValue<string>() == "object"
            ? o : new JsonObject { ["type"] = "object", ["properties"] = new JsonObject() };

    private static async Task<JsonObject> CallAsync(JsonObject? p, McpSessions sessions, string? sessionId, Guid? workspace, CancellationToken ct)
    {
        if (sessionId is null) throw new InvalidArgumentException("MCP_SESSION_REQUIRED", "Send the Mcp-Session-Id from initialize");
        var name = Str(p?["name"]) ?? throw new InvalidArgumentException("MCP_TOOL_REQUIRED", "params.name must be a string");
        if (p!["arguments"] is not (null or JsonObject)) throw new InvalidArgumentException("MCP_ARGUMENTS", "params.arguments must be an object");
        var args = p["arguments"] as JsonObject ?? new JsonObject();
        var result = await sessions.CallAsync(sessionId, workspace, name, args.ToJsonString(), ct);
        return new JsonObject
        {
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = Text(result.Json) }),
            ["isError"] = result.IsError,
        };
    }

    /// <summary>A JSON string result goes out as plain text; anything else as its JSON.</summary>
    private static string Text(string json) =>
        JsonNode.Parse(json) is JsonValue v && v.TryGetValue<string>(out var s) ? s : json;

    public static JsonObject Result(JsonNode id, JsonObject result) => new() { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result };

    public static JsonObject Error(JsonNode? id, int code, string message) =>
        new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };
}
