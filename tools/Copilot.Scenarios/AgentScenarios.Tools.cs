using System.Text;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Agents.Definitions;
using Copilot.Modules.Tools.Catalog;
using Microsoft.Extensions.AI;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class AgentScenarios
{
    private const string McpUrl = "https://mcp.test/mcp";

    private static IEnumerable<Scenario> ToolScenarios(AgentsFixture f)
    {
        yield return new("mcp_server_tools_prefixed_with_side_effects", () => McpTools(f));
        yield return new("mcp_url_ssrf_rejected", () => Ssrf(f));
        yield return new("test_tool_confirms_side_effects", () => TestTool(f));
        yield return new("run_calls_mcp_tool_and_pins_version", () => RunWithMcp(f));
        yield return new("mcp_unreachable_server_is_skipped", () => Unreachable(f));
        yield return new("mcp_tools_isolated_and_removable", () => Isolation(f));
    }

    private static Task<Guid> AddServer(AgentsFixture f, string name, string url, string? auth = null, Guid? who = null) =>
        f.As(who ?? f.Carol, m => m.Send(new AddMcpServerCommand(f.Workspace, name, url, auth)).AsTask());

    private static Task<List<ToolInfo>> Tools(AgentsFixture f, Guid? ws = null, Guid? who = null) =>
        f.As(who ?? f.Carol, m => m.Query(new ListToolsQuery(ws ?? f.Workspace)).AsTask());

    private static async Task<string?> McpTools(AgentsFixture f)
    {
        await AddServer(f, "docs", McpUrl, "Bearer mcp-token-4242");
        var tools = await Tools(f);
        var search = tools.SingleOrDefault(t => t.Name == "docs__search");
        var delete = tools.SingleOrDefault(t => t.Name == "docs__delete_page");
        var duplicate = await Throws<ConflictException>(() => AddServer(f, "docs", McpUrl));
        var viewer = await Throws<ForbiddenException>(() => AddServer(f, "x", McpUrl, null, f.Dave));
        var servers = await f.As(f.Dave, m => m.Query(new ListMcpServersQuery(f.Workspace)).AsTask());
        return Expect(search is { SideEffect: false, Source: "mcp:docs" }, "docs__search missing or not read-only")
            ?? Expect(delete is { SideEffect: true }, "a tool without readOnlyHint must count as side effect")
            ?? Expect(tools.Any(t => t.Name == "get_weather" && t.Source == "builtin"), "built-in tools missing")
            ?? Expect(f.Stub.CountKey("mcp-token-4242") >= 2, "Authorization header not sent to the MCP server")
            ?? Expect(await SecretAtRest(f, "mcp-token-4242") == false, "MCP token stored in plain text")
            ?? Expect(servers.Single().AuthHint == "…4242", "hint") ?? Expect(duplicate?.Reason == "TOOL_MCP_NAME_TAKEN", "duplicate name")
            ?? Expect(viewer is not null, "viewer added an MCP server");
    }

    private static async Task<bool> SecretAtRest(AgentsFixture f, string token)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT auth_secret FROM tools.mcp_servers WHERE auth_secret IS NOT NULL", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        var plain = Encoding.UTF8.GetBytes(token);
        while (await r.ReadAsync()) if (((byte[])r[0]).AsSpan().IndexOf(plain) >= 0) return true;
        return false;
    }

    private static async Task<string?> Ssrf(AgentsFixture f)
    {
        string[] bad = ["http://127.0.0.1:8080/mcp", "http://localhost/mcp", "http://169.254.169.254/latest", "http://10.0.0.5/mcp", "http://[::1]/mcp", "ftp://mcp.test/x"];
        var accepted = new List<string>();
        foreach (var url in bad)
            if (await Throws<ValidationException>(() => AddServer(f, "s" + accepted.Count + url.Length, url)) is null) accepted.Add(url);
        return Expect(accepted.Count == 0, "accepted " + string.Join(", ", accepted));
    }

    private static async Task<string?> TestTool(AgentsFixture f)
    {
        Task<ToolTestResult> Run(string name, string args, bool confirm = false) =>
            f.As(f.Carol, m => m.Send(new TestToolCommand(f.Workspace, name, args, confirm)).AsTask());
        var weather = await Run("get_weather", """{"city":"Huế"}""");
        var search = await Run("docs__search", """{"q":"hoàn tiền"}""");
        var unconfirmed = await Throws<PreconditionException>(() => Run("docs__delete_page", """{"id":"p1"}"""));
        var confirmed = await Run("docs__delete_page", """{"id":"p1"}""", true);
        var missing = await Throws<NotFoundException>(() => Run("nope", "{}"));
        return Expect(!weather.IsError && weather.ResultJson.Contains("Huế", StringComparison.Ordinal), $"weather: {weather.ResultJson}")
            ?? Expect(!search.IsError && search.ResultJson.Contains("found: hoàn tiền", StringComparison.Ordinal), $"search: {search.ResultJson}")
            ?? Expect(unconfirmed?.Reason == "TOOL_CONFIRM_REQUIRED", "side effect ran without confirmation")
            ?? Expect(confirmed.ResultJson.Contains("deleted: p1", StringComparison.Ordinal), $"confirmed: {confirmed.ResultJson}")
            ?? Expect(missing?.Reason == "TOOL_NOT_FOUND", "unknown tool");
    }

    private static async Task<string?> RunWithMcp(AgentsFixture f)
    {
        await Save(f, "docs-bot", Spec("Tra tài liệu.", "docs__*"));
        await Publish(f, "docs-bot");
        var model = new ScriptedChatClient(
            ScriptedTurn.Call("docs__search", "c1", new Dictionary<string, object?> { ["q"] = "BYOK" }),
            ScriptedTurn.Call("docs__delete_page", "c2", new Dictionary<string, object?> { ["id"] = "p9" }),
            ScriptedTurn.Say("Đã xoá."));
        var loop = f.Loop(model);
        var first = await Fixture.Collect(loop.RunAsync(new RunRequest("docs-bot", "t-2", [new ChatMessage(ChatRole.User, "tìm rồi xoá")], [], f.Carol.ToString(), f.Workspace.ToString()), default));
        var searched = first.OfType<ToolCallCompleted>().SingleOrDefault(e => e.CallId == "c1");
        var approval = first.OfType<ApprovalRequested>().SingleOrDefault();
        await Save(f, "docs-bot", Spec("Không còn tool.", "get_*"));
        await Publish(f, "docs-bot");
        var resumed = await Fixture.Collect(loop.ResumeAsync(new ResumeRequest(first[0].RunId, [new ApprovalDecision(approval?.ApprovalId ?? "", true, "carol")], []), default));
        var deleted = resumed.OfType<ToolCallCompleted>().SingleOrDefault(e => e.CallId == "c2");
        var offered = model.Requests[0].Options?.Tools?.Select(t => t.Name).Order().ToList() ?? [];
        return Expect(offered.SequenceEqual(["docs__delete_page", "docs__search"]), "tools offered: " + string.Join(",", offered))
            ?? Expect(searched is { IsError: false } && searched.ResultJson.Contains("found: BYOK", StringComparison.Ordinal), $"search: {searched?.ResultJson}")
            ?? Expect(approval?.Tool == "docs__delete_page", "MCP side effect did not ask for approval")
            ?? Expect(deleted is { IsError: false } && deleted.ResultJson.Contains("deleted: p9", StringComparison.Ordinal),
                $"resume must keep v1's tools after v2 was published: {deleted?.ResultJson}")
            ?? Expect(resumed.OfType<RunFinished>().Any(), "run did not finish");
    }

    private static async Task<string?> Unreachable(AgentsFixture f)
    {
        var id = await AddServer(f, "flaky", "https://mcp-down.test/mcp");
        var tools = await Tools(f);
        await f.As(f.Carol, m => m.Send(new RemoveMcpServerCommand(f.Workspace, id)).AsTask());
        return Expect(tools.Any(t => t.Name == "docs__search") && !tools.Any(t => t.Name.StartsWith("flaky__", StringComparison.Ordinal)), "an unreachable server must only drop its own tools");
    }

    private static async Task<string?> Isolation(AgentsFixture f)
    {
        var other = await Tools(f, f.Other, f.Dave);
        var docs = (await f.As(f.Carol, m => m.Query(new ListMcpServersQuery(f.Workspace)).AsTask())).Single(s => s.Name == "docs");
        await f.As(f.Carol, m => m.Send(new RemoveMcpServerCommand(f.Workspace, docs.Id)).AsTask());
        var after = await Tools(f);
        return Expect(!other.Any(t => t.Name.StartsWith("docs__", StringComparison.Ordinal)), "MCP tools leaked to another workspace")
            ?? Expect(!after.Any(t => t.Name.StartsWith("docs__", StringComparison.Ordinal)), "removed server still offers tools");
    }
}
