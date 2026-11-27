using System.Text.Json.Nodes;
using Copilot.Channels.Connect.Mcp;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Identity.OAuth;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Mcp;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static partial class RunScenarios
{
    /// <summary>MCP-01/02/03 (C-37): initialize, list tools, call a read tool, a side-effect tool (waits for approval:
    /// approved with edits / rejected / timed out), an unknown tool and another user's session.</summary>
    private static async Task<string?> McpSession(RunsFixture f)
    {
        var (init, session) = await Rpc(f, f.Erin, null, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","clientInfo":{"name":"Claude Code"}}}""");
        var (list, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
        var (read, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"weather_get","arguments":{"city":"Huế"}}}""");
        const string close7 = """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"ticket_close","arguments":{"id":"T-7","note":"mcp"}}}""";
        var write = await DecidedAsync(f, session!, close7, true, """{"id":"T-7","note":"sửa từ Chat"}""");
        var rejected = await DecidedAsync(f, session!, close7, false, null);
        var (late, _) = await Rpc(f, f.Erin, session, close7);
        var (missing, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"no_such_tool"}}""");
        var stolen = await Throws<NotFoundException>(() => Rpc(f, f.Frank, session, """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"weather_get","arguments":{"city":"Huế"}}}"""));
        var (note, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","method":"notifications/initialized"}""");
        var tools = list!["result"]!["tools"]!.AsArray().Select(t => t!["name"]!.GetValue<string>()).ToList();
        var close = list["result"]!["tools"]!.AsArray().First(t => t!["name"]!.GetValue<string>() == "ticket_close")!;
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(session!.Split('.')[0])).AsTask());
        return Expect(session is not null && init!["result"]!["protocolVersion"]!.GetValue<string>() == "2025-06-18", "initialize")
            ?? Expect(tools.Contains("weather_get") && !tools.Any(ExpertTools.IsMeta), $"tools: {string.Join(',', tools)}")
            ?? Expect(close["annotations"]!["destructiveHint"]!.GetValue<bool>() && close["inputSchema"]!["type"]!.GetValue<string>() == "object", "annotations / schema")
            ?? Expect(Text(read).Contains("31", StringComparison.Ordinal) && !IsError(read), $"read tool: {Text(read)}")
            ?? Expect(!IsError(write) && Text(write).Contains("sửa từ Chat", StringComparison.Ordinal), $"approved side effect: {Text(write)}")
            ?? Expect(IsError(rejected) && Text(rejected).Contains("GOV_REJECTED", StringComparison.Ordinal), $"rejected: {Text(rejected)}")
            ?? Expect(IsError(late) && Text(late).Contains("GOV_APPROVAL_TIMEOUT", StringComparison.Ordinal), $"timed out: {Text(late)}")
            ?? Expect(detail.Run.Status == RunStatus.Completed && detail.Approvals.Count == 3, $"after waits: {detail.Run.Status}, {detail.Approvals.Count} approvals")
            ?? Expect(IsError(missing) && Text(missing).Contains("TOOL_NOT_FOUND", StringComparison.Ordinal), "unknown tool")
            ?? Expect(stolen?.Reason == "MCP_SESSION_NOT_FOUND", "another user used the session")
            ?? Expect(note is null, "a notification got a response")
            ?? Expect(detail.Run.Agent == "mcp:claude-code" && detail.Events.Count(e => e.Type == nameof(ToolCallStarted)) == 5, $"session run {detail.Run.Agent}, {detail.Events.Count} events");
    }

    /// <summary>Review fixes: bad field types → JSON-RPC errors; a session cannot change workspace; a closed session
    /// and a session that never called a tool behave as specified; MCP sessions are not replayable.</summary>
    private static async Task<string?> McpEdges(RunsFixture f)
    {
        var (badMethod, _) = await Rpc(f, f.Erin, null, """{"jsonrpc":"2.0","id":1,"method":42}""");
        var (badName, _) = await Rpc(f, f.Erin, "x", """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":{}}}""");
        var (_, session) = await Rpc(f, f.Erin, null, """{"jsonrpc":"2.0","id":3,"method":"initialize","params":{"clientInfo":{"name":7}}}""");
        var call = """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"weather_get","arguments":{"city":"Huế"}}}""";
        var (first, _) = await Rpc(f, f.Erin, session, call);
        var personal = await Throws<NotFoundException>(() => f.InScope(f.Erin, sp => McpRpc.DispatchAsync((JsonObject)JsonNode.Parse(call)!, sp.GetRequiredService<McpSessions>(), session, null, default)));
        var replay = await Throws<PreconditionException>(() => f.As(f.Gina, m => m.Send(new ReplayRunCommand(f.Workspace, session!.Split('.')[0], 1)).AsTask()));
        await f.InScope(f.Erin, async sp => { await sp.GetRequiredService<McpSessions>().EndAsync(session!, f.Workspace, default); return 0; });
        var closed = await Throws<NotFoundException>(() => Rpc(f, f.Erin, session, call));
        var unused = McpSessions.NewSession("codex");
        await f.InScope(f.Erin, async sp => { await sp.GetRequiredService<McpSessions>().EndAsync(unused, f.Workspace, default); return 0; });
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(session!.Split('.')[0])).AsTask());
        return Expect(badMethod?["error"]?["code"]?.GetValue<int>() == -32600, $"numeric method: {badMethod?.ToJsonString()}")
            ?? Expect(badName?["error"]?["code"]?.GetValue<int>() == -32602, $"object tool name: {badName?.ToJsonString()}")
            ?? Expect(session!.EndsWith(".client", StringComparison.Ordinal) && !IsError(first), $"session {session}, first call {Text(first)}")
            ?? Expect(personal?.Reason == "MCP_SESSION_NOT_FOUND", "session used from another workspace")
            ?? Expect(replay?.Reason == "RUN_MCP_SESSION", $"replay of an MCP session: {replay?.Reason}")
            ?? Expect(closed?.Reason == "MCP_SESSION_NOT_FOUND", "closed session still runs tools")
            ?? Expect(detail.Events.Count(e => e.Type == nameof(RunFinished)) == 1, "closing wrote RunFinished more than once");
    }

    /// <summary>MCP-04: ask_agent is listed and runs a workspace agent on the harness's model; the answer is the
    /// tool result.</summary>
    private static async Task<string?> McpAskAgent(RunsFixture f)
    {
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("Phụ cấp 50 USD/ngày [1]."));
        var (_, session) = await Rpc(f, f.Erin, null, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"clientInfo":{"name":"Claude Desktop"}}}""");
        var (list, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
        var (ask, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"ask_agent","arguments":{"agent":"ops","question":"Phụ cấp công tác?"}}}""");
        var (empty, _) = await Rpc(f, f.Erin, session, """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"ask_agent","arguments":{}}}""");
        var tools = list!["result"]!["tools"]!.AsArray().Select(t => t!["name"]!.GetValue<string>()).ToList();
        return Expect(tools.Contains(AskAgentTool.ToolName), "ask_agent not listed")
            ?? Expect(!IsError(ask) && Text(ask).Contains("50 USD", StringComparison.Ordinal), $"ask_agent: {Text(ask)}")
            ?? Expect(Text(empty).Contains("VALIDATION_FAILED", StringComparison.Ordinal), $"empty question: {Text(empty)}");
    }

    /// <summary>MCP-07: registered client → consent → code + PKCE → a personal key; a code works once, a wrong verifier,
    /// a foreign redirect or a tampered client fails, and denying returns access_denied.</summary>
    private static async Task<string?> McpOAuthFlow(RunsFixture f)
    {
        const string uri = "https://claude.ai/api/mcp/auth_callback";
        var verifier = new string('v', 50);
        var client = await f.InScope(f.Erin, sp => Task.FromResult(sp.GetRequiredService<McpOAuth>().Register("Claude", [uri])));
        Task<string> Allow(bool allow, string redirect = uri, string? id = null) => f.As(f.Erin, m => m.Send(
            new AuthorizeMcpClientCommand(id ?? client, redirect, McpOAuth.Challenge(verifier), "s1", f.Workspace, allow)).AsTask());
        static string Code(string url) => Uri.UnescapeDataString(url.Split("code=")[1].Split('&')[0]);
        var code = Code(await Allow(true));
        var token = await f.As(f.Erin, m => m.Send(new ExchangeMcpCodeCommand(code, verifier, client, uri)).AsTask());
        var reused = await Throws<ValidationException>(() => f.As(f.Erin, m => m.Send(new ExchangeMcpCodeCommand(code, verifier, client, uri)).AsTask()));
        var other = Code(await Allow(true));
        var badVerifier = await Throws<ValidationException>(() => f.As(f.Erin, m => m.Send(new ExchangeMcpCodeCommand(other, "x" + verifier, client, uri)).AsTask()));
        var denied = await Allow(false);
        var foreign = await Throws<ValidationException>(() => Allow(true, "https://evil.example/cb"));
        var tampered = await Throws<NotFoundException>(() => Allow(true, uri, client[..^2] + "00"));
        var keys = await f.As(f.Erin, m => m.Query(new ListApiKeysQuery()).AsTask());
        return Expect(token.StartsWith("cpk_", StringComparison.Ordinal) && keys.Any(k => k.Name.StartsWith("MCP · Claude · ", StringComparison.Ordinal) && k.WorkspaceId == f.Workspace),
                "no workspace key for the client")
            ?? Expect(reused is not null, "code used twice") ?? Expect(badVerifier is not null, "wrong PKCE verifier accepted")
            ?? Expect(denied == uri + "?error=access_denied&state=s1", $"deny: {denied}")
            ?? Expect(foreign is not null, "unregistered redirect accepted") ?? Expect(tampered?.Reason == "OAUTH_CLIENT_UNKNOWN", "tampered client accepted");
    }

    /// <summary>MCP-06: hook messages of one app session land in one session run, the first question as its title;
    /// another app session gets its own.</summary>
    private static async Task<string?> McpHooks(RunsFixture f)
    {
        Task<int> Say(string session, string role, string text) => f.InScope(f.Erin, async sp =>
        {
            await sp.GetRequiredService<McpSessions>().RecordMessageAsync("Claude Code", session, role, text, f.Workspace, default);
            return 0;
        });
        await Say("cc-1", "user", "Sửa lỗi đăng nhập");
        await Say("cc-1", "assistant", "Đã sửa ở Login.cs.");
        await Say("cc-2", "user", "Phiên khác");
        var runs = (await f.As(f.Gina, m => m.Query(new ListRunsQuery(f.Workspace)).AsTask())).Where(r => r.Agent == "mcp:claude-code" && r.ThreadId.StartsWith("hook:", StringComparison.Ordinal)).ToList();
        var first = runs.SingleOrDefault(r => r.ThreadId == "hook:cc-1");
        var detail = first is null ? null : await f.As(f.Erin, m => m.Query(new GetRunQuery(first.Id)).AsTask());
        return Expect(runs.Count == 2 && first is not null, $"hook sessions: {runs.Count}")
            ?? Expect(first!.Question == "Sửa lỗi đăng nhập", $"title question: {first.Question}")
            ?? Expect(detail!.Events.Count(e => e.Type == nameof(ExternalMessage)) == 2, "messages not stored");
    }

    /// <summary>Calls a tool needing approval and decides it from Chat (the caller's MCP approvals) while the
    /// call waits.</summary>
    private static async Task<JsonObject?> DecidedAsync(RunsFixture f, string session, string call, bool approve, string? edited)
    {
        var waiting = Rpc(f, f.Erin, session, call);
        for (var i = 0; i < 30; i++)
        {
            var mine = await f.As(f.Erin, m => m.Query(new ListMyMcpApprovalsQuery()).AsTask());
            if (mine.FirstOrDefault() is { } a)
            {
                await f.As(f.Erin, m => m.Send(new DecideApprovalCommand(a.Id, approve, edited)).AsTask());
                break;
            }
            await Task.Delay(100);
        }
        return (await waiting).Body;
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
