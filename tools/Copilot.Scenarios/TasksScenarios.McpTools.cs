using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Plugin;
using Copilot.Modules.Tasks.Projects;

namespace Copilot.Scenarios;

public static class TasksMcpToolsScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_mcp_http_round_trip_and_denial", () => RoundTrip(f));
    }

    private static async Task<string?> RoundTrip(RunsFixture f)
    {
        if (Http() is null) return "COPILOT_PUBLIC_URL is not set; a running host on the scenario database is needed";
        var key = "Q" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, "Dự án MCP tools", "")).AsTask());
        var other = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("R" + key[1..], "Dự án khác", "")).AsTask());
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, p.Id, "erin@copilot.local", ProjectRoles.Read);
            var (frank, erin) = ((await f.As(f.Frank, m => m.Send(new CreateApiKeyCommand("mcp tools " + key, p.WorkspaceId)).AsTask())).Token,
                (await f.As(f.Erin, m => m.Send(new CreateApiKeyCommand("mcp tools ro " + key)).AsTask())).Token);
            var session = await InitAsync(frank);
            var names = (await RpcAsync(frank, session, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}"""))?["result"]?["tools"]?.AsArray()
                .Select(t => t!["name"]!.GetValue<string>()).ToList() ?? [];
            var projects = Text(await CallAsync(frank, session, 3, "list_projects", "{}"));
            var created = Node(await ApprovedAsync(f, f.Frank, frank, session, 4, "create_task", $$"""{"project":"{{key}}","title":"Việc từ Claude Code"}"""));
            var taskKey = created?["key"]?.GetValue<string>() ?? "";
            var updated = Node(await ApprovedAsync(f, f.Frank, frank, session, 5, "update_task",
                $$"""{"project":"{{key}}","task":"{{taskKey}}","priority":"high","estimate_minutes":"90","labels":"mcp,agent","description":"Mô tả mới"}"""));
            var commented = Text(await ApprovedAsync(f, f.Frank, frank, session, 6, "add_comment", $$"""{"project":"{{key}}","task":"{{taskKey}}","body":"Đã xong phần API"}"""));
            var got = Node(await CallAsync(frank, session, 7, "get_task", $$"""{"project":"{{key}}","task":"{{taskKey.ToLowerInvariant()}}"}"""));
            var listed = Text(await CallAsync(frank, session, 8, "list_tasks", $$"""{"project":"{{key}}","query":"claude code"}"""));
            var denial = await DenialAsync(f, erin, key, taskKey, other.Key);
            var deleted = Text(await ApprovedAsync(f, f.Frank, frank, session, 9, "delete_tasks", $$"""{"project":"{{key}}","tasks":"{{taskKey}}"}"""));
            return Expect(ProjectTaskTools.Names.All(names.Contains), $"tools/list: {string.Join(',', names)}")
                ?? Expect(projects.Contains(key, StringComparison.Ordinal) && !projects.Contains(other.Key, StringComparison.Ordinal), $"list_projects: {projects}")
                ?? Expect(taskKey.StartsWith(key + "-", StringComparison.Ordinal), $"create_task: {created?.ToJsonString()}")
                ?? Expect(updated?["priority"]?.GetValue<string>() == "high" && updated["estimate_minutes"]?.GetValue<int>() == 90, $"update_task: {updated?.ToJsonString()}")
                ?? Expect(commented.Contains("comment_id", StringComparison.Ordinal), $"add_comment: {commented}")
                ?? Expect(got?["key"]?.GetValue<string>() == taskKey && (got["comments"]?.AsArray() ?? []).Any(c => c!["body"]!.GetValue<string>().Contains("Đã xong phần API", StringComparison.Ordinal))
                    && got["description"]!.GetValue<string>().Contains("Mô tả mới", StringComparison.Ordinal) && got["pull_requests"] is JsonArray, $"get_task: {got?.ToJsonString()}")
                ?? Expect(listed.Contains(taskKey, StringComparison.Ordinal), $"list_tasks: {listed}")
                ?? denial
                ?? Expect(deleted.Contains("\"deleted\":1", StringComparison.Ordinal), $"delete_tasks: {deleted}");
        }
        finally { await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask()); await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(other.Id)).AsTask()); }
    }

    private static async Task<string?> DenialAsync(RunsFixture f, string erin, string key, string taskKey, string otherKey)
    {
        var session = await InitAsync(erin);
        var read = Text(await CallAsync(erin, session, 2, "get_task", $$"""{"project":"{{key}}","task":"{{taskKey}}"}"""));
        var write = Text(await ApprovedAsync(f, f.Erin, erin, session, 3, "create_task", $$"""{"project":"{{key}}","title":"Không được tạo"}"""));
        var hidden = Text(await CallAsync(erin, session, 4, "list_tasks", $$"""{"project":"{{otherKey}}"}"""));
        var projects = Text(await CallAsync(erin, session, 5, "list_projects", "{}"));
        return Expect(read.Contains(taskKey, StringComparison.Ordinal), $"read member get_task: {read}")
            ?? Expect(write.Contains("TASKS_PROJECT_ROLE", StringComparison.Ordinal) || write.Contains("IAM_PERMISSION_DENIED", StringComparison.Ordinal),
                $"read member created a task: {write}")
            ?? Expect(hidden.Contains("TASKS_PROJECT_NOT_FOUND", StringComparison.Ordinal), $"non-member reached another project: {hidden}")
            ?? Expect(projects.Contains(key, StringComparison.Ordinal) && !projects.Contains(otherKey, StringComparison.Ordinal), $"member projects: {projects}");
    }

    private static async Task<JsonObject?> ApprovedAsync(RunsFixture f, Guid user, string key, string session, int id, string tool, string args)
    {
        var waiting = CallAsync(key, session, id, tool, args);
        for (var i = 0; i < 100 && !waiting.IsCompleted; i++)
        {
            var mine = await f.As(user, m => m.Query(new ListMyMcpApprovalsQuery()).AsTask());
            if (mine.FirstOrDefault(a => a.Tool == tool) is { } a)
            {
                await f.As(user, m => m.Send(new DecideApprovalCommand(a.Id, true)).AsTask());
                break;
            }
            await Task.Delay(200);
        }
        return await waiting;
    }

    private static async Task<string> InitAsync(string key)
    {
        using var response = await PostAsync(key, null, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","clientInfo":{"name":"Claude Code"}}}""");
        return response.Headers.TryGetValues("Mcp-Session-Id", out var values) ? values.First()
            : throw new InvalidOperationException($"initialize: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static Task<JsonObject?> CallAsync(string key, string session, int id, string tool, string args) =>
        RpcAsync(key, session, $$"""{"jsonrpc":"2.0","id":{{id}},"method":"tools/call","params":{"name":"{{tool}}","arguments":""" + args + "}}");

    private static async Task<JsonObject?> RpcAsync(string key, string session, string json)
    {
        using var response = await PostAsync(key, session, json);
        var text = await response.Content.ReadAsStringAsync();
        return response.IsSuccessStatusCode ? JsonNode.Parse(text) as JsonObject : throw new InvalidOperationException($"POST /mcp: {(int)response.StatusCode} {text}");
    }

    private static async Task<HttpResponseMessage> PostAsync(string key, string? session, string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp") { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        if (session is not null) request.Headers.Add("Mcp-Session-Id", session);
        return await Http()!.SendAsync(request);
    }

    private static HttpClient? client;

    private static HttpClient? Http() =>
        client ??= Environment.GetEnvironmentVariable("COPILOT_PUBLIC_URL") is { Length: > 0 } url
            ? new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(180) } : null;

    private static string Text(JsonObject? reply) => reply?["result"]?["content"]?[0]?["text"]?.GetValue<string>() ?? reply?.ToJsonString() ?? "";

    private static JsonObject? Node(JsonObject? reply) => JsonNode.Parse(Text(reply)) as JsonObject;

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
