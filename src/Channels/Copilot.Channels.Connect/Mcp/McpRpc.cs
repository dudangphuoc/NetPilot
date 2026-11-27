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

    public static async Task<Reply> DispatchAsync(JsonObject message, McpSessions sessions, string? sessionId, Guid? workspace, CancellationToken ct)
    {
        var id = message["id"]?.DeepClone();
        var method = message["method"]?.GetValue<string>() ?? "";
        if (id is null) return new(null);
        try
        {
            return method switch
            {
                "initialize" => await InitializeAsync(id, message["params"] as JsonObject, sessions, workspace, ct),
                "ping" => new(Result(id, new JsonObject())),
                "tools/list" => new(Result(id, ToolList(await sessions.ToolsAsync(workspace, ct)))),
                "tools/call" => new(Result(id, await CallAsync(message["params"] as JsonObject, sessions, sessionId, ct))),
                _ => new(Error(id, -32601, $"Method not found: {method}")),
            };
        }
        catch (AppException e) { return new(Error(id, -32602, $"{e.Reason}: {e.Message}")); }
    }

    private static async Task<Reply> InitializeAsync(JsonNode id, JsonObject? p, McpSessions sessions, Guid? workspace, CancellationToken ct)
    {
        var asked = p?["protocolVersion"]?.GetValue<string>();
        var client = p?["clientInfo"]?["name"]?.GetValue<string>() ?? "client";
        var session = await sessions.StartAsync(client, workspace, ct);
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

    private static async Task<JsonObject> CallAsync(JsonObject? p, McpSessions sessions, string? sessionId, CancellationToken ct)
    {
        if (sessionId is null) throw new InvalidArgumentException("MCP_SESSION_REQUIRED", "Send the Mcp-Session-Id from initialize");
        var name = p?["name"]?.GetValue<string>() ?? throw new InvalidArgumentException("MCP_TOOL_REQUIRED", "params.name is required");
        var args = p["arguments"] as JsonObject ?? new JsonObject();
        var result = await sessions.CallAsync(sessionId, name, args.ToJsonString(), ct);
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
