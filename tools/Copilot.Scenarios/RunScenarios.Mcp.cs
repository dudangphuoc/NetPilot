using System.Text.Json.Nodes;
using Copilot.Channels.Connect.Mcp;
using Copilot.Harness;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Mcp;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static partial class RunScenarios
{
    /// <summary>MCP-01/02 (C-37): initialize, list tools, call a read tool, a side-effect tool (approval → error),
    /// an unknown tool and another user's session; the session is the caller's run.</summary>
    private static async Task<string?> McpSession(RunsFixture f)
    {
        var (init, session) = await Rpc(f, f.Erin, null, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","clientInfo":{"name":"Claude Code"}}}""");
        var (list, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
        var (read, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"weather_get","arguments":{"city":"Huế"}}}""");
        var (write, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"ticket_close","arguments":{"id":"T-7","note":"mcp"}}}""");
        var (missing, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"no_such_tool"}}""");
        var (stolen, _) = await Rpc(f, f.Frank, session, """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"weather_get","arguments":{"city":"Huế"}}}""");
        var (note, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","method":"notifications/initialized"}""");
        var tools = list!["result"]!["tools"]!.AsArray().Select(t => t!["name"]!.GetValue<string>()).ToList();
        var close = list["result"]!["tools"]!.AsArray().First(t => t!["name"]!.GetValue<string>() == "ticket_close")!;
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(session!)).AsTask());
        return Expect(session is not null && init!["result"]!["protocolVersion"]!.GetValue<string>() == "2025-06-18", "initialize")
            ?? Expect(tools.Contains("weather_get") && !tools.Any(ExpertTools.IsMeta), $"tools: {string.Join(',', tools)}")
            ?? Expect(close["annotations"]!["destructiveHint"]!.GetValue<bool>() && close["inputSchema"]!["type"]!.GetValue<string>() == "object", "annotations / schema")
            ?? Expect(Text(read).Contains("31", StringComparison.Ordinal) && !IsError(read), $"read tool: {Text(read)}")
            ?? Expect(IsError(write) && Text(write).Contains("GOV_APPROVAL_REQUIRED", StringComparison.Ordinal), $"side effect: {Text(write)}")
            ?? Expect(IsError(missing) && Text(missing).Contains("TOOL_NOT_FOUND", StringComparison.Ordinal), "unknown tool")
            ?? Expect(stolen!["error"]?["message"]?.GetValue<string>()?.Contains("MCP_SESSION_NOT_FOUND", StringComparison.Ordinal) == true, "another user used the session")
            ?? Expect(note is null, "a notification got a response")
            ?? Expect(detail.Run.Agent == "mcp:claude-code" && detail.Events.Count(e => e.Type == nameof(ToolCallStarted)) == 3, $"session run {detail.Run.Agent}, {detail.Events.Count} events");
    }

    private static async Task<(JsonObject? Body, string? Session)> Rpc(RunsFixture f, Guid user, string? session, string json) =>
        await f.InScope(user, async sp =>
        {
            var sessions = sp.GetRequiredService<McpSessions>();
            var reply = await McpRpc.DispatchAsync((JsonObject)JsonNode.Parse(json)!, sessions, session, await sessions.WorkspaceAsync(f.Workspace, default), default);
            return (reply.Body, reply.SessionId ?? session);
        });

    private static string Text(JsonObject? reply) => reply?["result"]?["content"]?[0]?["text"]?.GetValue<string>() ?? reply?.ToJsonString() ?? "";

    private static bool IsError(JsonObject? reply) => reply?["result"]?["isError"]?.GetValue<bool>() == true;
}
