using System.Text.Json.Nodes;
using Copilot.Channels.Connect.Mcp;
using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Runs.Mcp;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static class TasksP11W13Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w13_mcp_key_lists_and_calls_task_tools", () => ListAndCall(f));
        yield return new("tasks_p11w13_key_of_other_project_cannot_read", () => Isolation(f));
    }

    private static async Task<string?> ListAndCall(RunsFixture f)
    {
        var p = await CreateAsync(f, "Dự án MCP");
        try
        {
            var item = await AddItemAsync(f, p, "Việc qua MCP");
            var key = await KeyAsync(f, p);
            var session = await InitAsync(f, key);
            var list = await Rpc(f, key, session, null, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
            var names = list?["result"]?["tools"]?.AsArray().Select(t => t!["name"]!.GetValue<string>()).ToList() ?? [];
            var listed = Text(await Rpc(f, key, session, null, Call(3, "task_list", "{}")));
            var commented = Text(await Rpc(f, key, session, null, Call(4, "task_comment", $$"""{"id":"{{item.Id}}","body":"từ MCP"}""")));
            var comments = await f.As(f.Frank, m => m.Query(new ListTaskCommentsQuery(p.WorkspaceId, item.Id, 50)).AsTask());
            string[] expected = ["task_list", "task_get", "task_create", "task_update", "task_set_field", "task_comment", "task_worklog_add",
                "project_fields", "project_insights"];
            return Expect(expected.All(names.Contains), $"tools: {string.Join(',', names)}")
                ?? Expect(listed.Contains("Việc qua MCP", StringComparison.Ordinal) && listed.Contains(item.Key, StringComparison.Ordinal), $"task_list: {listed}")
                ?? Expect(commented.Contains("comment_id", StringComparison.Ordinal), $"task_comment: {commented}")
                ?? Expect(comments.Any(c => c.Body == "từ MCP"), "comment not saved");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Isolation(RunsFixture f)
    {
        var a = await CreateAsync(f, "Dự án A kín");
        var b = await CreateAsync(f, "Dự án B kín");
        try
        {
            var item = await AddItemAsync(f, a, "Bí mật của A");
            var keyB = await KeyAsync(f, b);
            var session = await InitAsync(f, keyB);
            var listed = Text(await Rpc(f, keyB, session, null, Call(2, "task_list", "{}")));
            var got = Text(await Rpc(f, keyB, session, null, Call(3, "task_get", $$"""{"id":"{{item.Id}}"}""")));
            var other = await Throws<ForbiddenException>(() => Rpc(f, keyB, session, a.WorkspaceId, Call(4, "task_list", "{}")));
            return Expect(!listed.Contains("Bí mật của A", StringComparison.Ordinal) && listed.Contains("items", StringComparison.Ordinal), $"B listed A: {listed}")
                ?? Expect(!got.Contains("Bí mật của A", StringComparison.Ordinal) && got.Contains("TASKS_ITEM_NOT_FOUND", StringComparison.Ordinal), $"B read A: {got}")
                ?? Expect(other?.Reason == "MCP_WORKSPACE_KEY", $"key of B opened A: {other?.Reason}");
        }
        finally
        {
            await DeleteAsync(f, a);
            await DeleteAsync(f, b);
        }
    }

    private static async Task<ProjectDetailRow> CreateAsync(RunsFixture f, string name)
    {
        var key = "M" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        return await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, name, "")).AsTask());
    }

    private static Task<ItemRow> AddItemAsync(RunsFixture f, ProjectDetailRow p, string title) =>
        f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, [])).AsTask());

    private static async Task<string> KeyAsync(RunsFixture f, ProjectDetailRow p) =>
        (await f.As(f.Frank, m => m.Send(new CreateApiKeyCommand("mcp " + p.Key, p.WorkspaceId)).AsTask())).Token;

    private static async Task<string?> InitAsync(RunsFixture f, string key) =>
        (await RpcSession(f, key, null, null, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"clientInfo":{"name":"Claude Code"}}}""")).Session;

    private static async Task<JsonObject?> Rpc(RunsFixture f, string key, string? session, Guid? requested, string json) =>
        (await RpcSession(f, key, session, requested, json)).Body;

    private static async Task<(JsonObject? Body, string? Session)> RpcSession(RunsFixture f, string key, string? session, Guid? requested, string json)
    {
        await using var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope();
        var sp = scope.ServiceProvider;
        if (!await sp.GetRequiredService<RequestAuthenticator>().AuthenticateAsync(new RequestCredentials("Bearer " + key, null, false), default))
            throw new InvalidOperationException("API key rejected");
        var sessions = sp.GetRequiredService<McpSessions>();
        var reply = await McpRpc.DispatchAsync((JsonObject)JsonNode.Parse(json)!, sessions, session, await sessions.WorkspaceAsync(requested, default), default);
        return (reply.Body, reply.SessionId ?? session);
    }

    private static string Call(int id, string tool, string args) =>
        $$"""{"jsonrpc":"2.0","id":{{id}},"method":"tools/call","params":{"name":"{{tool}}","arguments":""" + args + "}}";

    private static string Text(JsonObject? reply) => reply?["result"]?["content"]?[0]?["text"]?.GetValue<string>() ?? reply?.ToJsonString() ?? "";

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
