using System.Text.Json.Nodes;
using Copilot.Channels.Connect.Mcp;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Context;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class RunScenarios
{
    private const string McpDeployContent = "---\nname: deploy\ndescription: Roll out zeppelin harbour releases\n---\n# Deploy\nZeppelin harbour rollout checklist: drain, migrate, verify.";

    private static IEnumerable<Scenario> McpContextScenarios(RunsFixture f)
    {
        var seed = new Lazy<Task<(Guid OtherWorkspace, string Shared, string Workspace, string Other, string Personal)>>(() => McpContextSeedAsync(f));
        yield return new("mcp_context_initialize_capabilities", () => McpContextInitialize(f));
        yield return new("mcp_context_resources_list_read", async () => await McpContextResources(f, await seed.Value));
        yield return new("mcp_context_prompts", async () => await McpContextPrompts(f, await seed.Value));
        yield return new("mcp_context_tools_call", async () =>
        {
            try { return await McpContextTools(f, await seed.Value); }
            finally { if (seed.IsValueCreated) await McpContextCleanupAsync(f); }
        });
    }

    private static async Task<string?> McpContextInitialize(RunsFixture f)
    {
        var (init, session) = await CtxRpc(f, f.Erin, null, f.Workspace, null, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","clientInfo":{"name":"Claude Code"}}}""");
        var (templates, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, """{"jsonrpc":"2.0","id":2,"method":"resources/templates/list"}""");
        var caps = init?["result"]?["capabilities"];
        var uris = templates?["result"]?["resourceTemplates"]?.AsArray().Select(t => t!["uriTemplate"]!.GetValue<string>()).ToList() ?? [];
        return Expect(session is not null && caps?["tools"] is JsonObject, $"initialize: {init?.ToJsonString()}")
            ?? Expect(caps?["resources"]?["subscribe"]?.GetValue<bool>() == false && caps?["resources"]?["listChanged"]?.GetValue<bool>() == false, "resources capability")
            ?? Expect(caps?["prompts"]?["listChanged"]?.GetValue<bool>() == false, "prompts capability")
            ?? Expect(init!["result"]!["instructions"]!.GetValue<string>().Contains("context://", StringComparison.Ordinal), "instructions do not mention context")
            ?? Expect(uris.SequenceEqual(["context://shared/{pack}/{path}", "context://workspace/{pack}/{path}", "context://personal/{pack}/{path}"]), $"templates: {string.Join(',', uris)}");
    }

    private static async Task<string?> McpContextResources(RunsFixture f, (Guid OtherWorkspace, string Shared, string Workspace, string Other, string Personal) s)
    {
        var mine = await CtxListAllAsync(f, f.Erin, f.Workspace, null);
        var none = await CtxListAllAsync(f, f.Erin, null, null);
        var revoked = await Throws<ForbiddenException>(() => CtxListAllAsync(f, f.Erin, null, s.OtherWorkspace));
        var deploy = $"context://workspace/{s.Workspace}/skills/deploy/SKILL.md";
        var (read, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, CtxJson("resources/read", new JsonObject { ["uri"] = deploy }));
        var (foreign, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, CtxJson("resources/read", new JsonObject { ["uri"] = $"context://workspace/{s.Other}/notes/secret.md" }));
        var (personal, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, CtxJson("resources/read", new JsonObject { ["uri"] = $"context://personal/{s.Personal}/skills/private/SKILL.md" }));
        var (badParams, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, """{"jsonrpc":"2.0","id":4,"method":"resources/read","params":{}}""");
        var keyed = await Throws<ForbiddenException>(() => CtxRpc(f, f.Erin, null, f.Workspace, s.OtherWorkspace, """{"jsonrpc":"2.0","id":5,"method":"resources/list"}"""));
        var mineUris = mine.Pages.SelectMany(p => p).ToList();
        var noneUris = none.Pages.SelectMany(p => p).ToList();
        return Expect(mineUris.Count(u => u.StartsWith($"context://workspace/{s.Workspace}/", StringComparison.Ordinal)) == 103, $"workspace items listed: {mineUris.Count}")
            ?? Expect(mineUris.Any(u => u.StartsWith($"context://shared/{s.Shared}/", StringComparison.Ordinal)), "shared items missing with a workspace")
            ?? Expect(!mineUris.Any(u => u.Contains(s.Other, StringComparison.Ordinal) || u.Contains(s.Personal, StringComparison.Ordinal)), "another workspace or another user's items listed")
            ?? Expect(mine.Pages.Count >= 2 && mine.Pages[0].Count == McpResources.PageSize && mine.Cursors[0] == mine.Pages[0][^1], $"paging: {string.Join('/', mine.Pages.Select(p => p.Count))}")
            ?? Expect(mineUris.Distinct().Count() == mineUris.Count && mineUris.Zip(mineUris.Skip(1)).All(x => string.CompareOrdinal(x.First, x.Second) < 0), "pages overlap or are out of order")
            ?? Expect(noneUris.Count > 0 && noneUris.All(u => u.StartsWith("context://shared/", StringComparison.Ordinal)), $"no workspace: {string.Join(',', noneUris.Take(3))}")
            ?? Expect(revoked is not null, "a key bound to a workspace the user cannot read still lists it")
            ?? Expect(read?["result"]?["contents"]?[0]?["text"]?.GetValue<string>() == McpDeployContent && read!["result"]!["contents"]![0]!["mimeType"]!.GetValue<string>() == "text/markdown", $"read: {read?.ToJsonString()}")
            ?? Expect(McpErrorCode(foreign) == McpResources.NotFoundCode && McpErrorText(foreign).StartsWith("KNOWLEDGE_CONTEXT_NOT_FOUND", StringComparison.Ordinal), $"other workspace: {foreign?.ToJsonString()}")
            ?? Expect(McpErrorCode(personal) == McpResources.NotFoundCode, $"another user's personal item: {personal?.ToJsonString()}")
            ?? Expect(McpErrorCode(badParams) == -32602, $"missing uri: {badParams?.ToJsonString()}")
            ?? Expect(keyed?.Reason == "MCP_WORKSPACE_KEY", $"key bound elsewhere with a header: {keyed?.Reason}");
    }

    private static async Task<string?> McpContextPrompts(RunsFixture f, (Guid OtherWorkspace, string Shared, string Workspace, string Other, string Personal) s)
    {
        var (list, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, """{"jsonrpc":"2.0","id":1,"method":"prompts/list"}""");
        var (frank, _) = await CtxRpc(f, f.Frank, null, f.Workspace, null, """{"jsonrpc":"2.0","id":2,"method":"prompts/list"}""");
        var name = $"workspace.{s.Workspace}.deploy";
        var (got, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, CtxJson("prompts/get", new JsonObject { ["name"] = name, ["arguments"] = new JsonObject { ["task"] = "ship v2" } }));
        var (plain, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, CtxJson("prompts/get", new JsonObject { ["name"] = name }));
        var (unknown, _) = await CtxRpc(f, f.Erin, null, f.Workspace, null, """{"jsonrpc":"2.0","id":5,"method":"prompts/get","params":{"name":"workspace.nope.nothing"}}""");
        var names = list?["result"]?["prompts"]?.AsArray().Select(p => p!["name"]!.GetValue<string>()).ToList() ?? [];
        var frankNames = frank?["result"]?["prompts"]?.AsArray().Select(p => p!["name"]!.GetValue<string>()).ToList() ?? [];
        var text = got?["result"]?["messages"]?[0]?["content"]?["text"]?.GetValue<string>() ?? "";
        var mine = names.Where(n => n.StartsWith($"workspace.{s.Workspace}.", StringComparison.Ordinal) || n.StartsWith($"shared.{s.Shared}.", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList();
        var arg = list?["result"]?["prompts"]?.AsArray().FirstOrDefault(p => p!["name"]!.GetValue<string>() == name)?["arguments"]?[0];
        return Expect(mine.SequenceEqual([$"shared.{s.Shared}.review", name]), $"prompts: {string.Join(',', mine)}")
            ?? Expect(!names.Any(n => n.Contains(s.Personal, StringComparison.Ordinal)) && frankNames.Contains($"personal.{s.Personal}.private"), "personal skills leak or are missing for their owner")
            ?? Expect(arg?["name"]?.GetValue<string>() == "task" && arg["required"]?.GetValue<bool>() == false, $"arguments: {arg?.ToJsonString()}")
            ?? Expect(text == McpDeployContent + "\n\nTask: ship v2" && got!["result"]!["messages"]![0]!["role"]!.GetValue<string>() == "user", $"prompts/get: {got?.ToJsonString()}")
            ?? Expect(got!["result"]!["description"]?.GetValue<string>() == "Roll out zeppelin harbour releases", $"description: {got["result"]!["description"]}")
            ?? Expect(plain?["result"]?["messages"]?[0]?["content"]?["text"]?.GetValue<string>() == McpDeployContent, "prompts/get without task")
            ?? Expect(McpErrorCode(unknown) == -32602, $"unknown prompt: {unknown?.ToJsonString()}");
    }

    private static async Task<string?> McpContextTools(RunsFixture f, (Guid OtherWorkspace, string Shared, string Workspace, string Other, string Personal) s)
    {
        for (var i = 0; i < 50 && await f.InScope(f.Erin, sp => sp.GetRequiredService<ContextEmbedder>().EmbedNextAsync(default)); i++) { }
        var (_, session) = await CtxRpc(f, f.Erin, null, f.Workspace, null, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"clientInfo":{"name":"Claude Code"}}}""");
        var (list, _) = await CtxRpc(f, f.Erin, session, f.Workspace, null, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
        var (search, _) = await CtxRpc(f, f.Erin, session, f.Workspace, null, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"context_search","arguments":{"query":"zeppelin harbour rollout","limit":3}}}""");
        var deploy = $"context://workspace/{s.Workspace}/skills/deploy/SKILL.md";
        var (get, _) = await CtxRpc(f, f.Erin, session, f.Workspace, null, CtxJson("tools/call", new JsonObject { ["name"] = "context_get", ["arguments"] = new JsonObject { ["uri"] = deploy } }));
        var tools = list?["result"]?["tools"]?.AsArray().Select(t => t!["name"]!.GetValue<string>()).ToList() ?? [];
        var hits = JsonNode.Parse(Text(search)) is JsonObject o ? o["results"]?.AsArray().Select(r => r!["uri"]!.GetValue<string>()).ToList() ?? [] : [];
        var content = JsonNode.Parse(Text(get)) is JsonObject g ? g["content"]?.GetValue<string>() : null;
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(session!.Split('.')[0])).AsTask());
        return Expect(tools.Contains("context_list") && tools.Contains("context_get") && tools.Contains("context_search"), $"tools: {string.Join(',', tools)}")
            ?? Expect(!IsError(search) && hits.FirstOrDefault() == deploy, $"context_search: {Text(search)}")
            ?? Expect(!hits.Any(h => h.Contains(s.Other, StringComparison.Ordinal) || h.Contains(s.Personal, StringComparison.Ordinal)), "search crossed workspace or user")
            ?? Expect(!IsError(get) && content == McpDeployContent, $"context_get: {Text(get)}")
            ?? Expect(detail.Events.Count(e => e.Type == nameof(ToolCallStarted)) == 2, $"session events: {detail.Events.Count}");
    }

    private static async Task<(JsonObject? Body, string? Session)> CtxRpc(RunsFixture f, Guid user, string? session, Guid? requested, Guid? keyWorkspace, string json)
    {
        await using var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope();
        var sp = scope.ServiceProvider;
        sp.GetRequiredService<CurrentUser>().SignIn(user, false, keyWorkspace);
        var sessions = sp.GetRequiredService<McpSessions>();
        var workspace = await sessions.WorkspaceAsync(requested, default);
        var access = new McpContextAccess(sp.GetRequiredService<IContextReader>(), new ContextScope(workspace, user));
        var reply = await McpRpc.DispatchAsync((JsonObject)JsonNode.Parse(json)!, sessions, session, workspace, default, access);
        return (reply.Body, reply.SessionId ?? session);
    }

    private static async Task<(List<List<string>> Pages, List<string?> Cursors)> CtxListAllAsync(RunsFixture f, Guid user, Guid? requested, Guid? keyWorkspace)
    {
        List<List<string>> pages = [];
        List<string?> cursors = [];
        string? cursor = null;
        for (var i = 0; i < 50; i++)
        {
            var (body, _) = await CtxRpc(f, user, null, requested, keyWorkspace, CtxJson("resources/list", cursor is null ? new JsonObject() : new JsonObject { ["cursor"] = cursor }));
            var result = body?["result"] ?? throw new InvalidOperationException("resources/list: " + body?.ToJsonString());
            pages.Add([.. result["resources"]!.AsArray().Select(r => r!["uri"]!.GetValue<string>())]);
            cursor = result["nextCursor"]?.GetValue<string>();
            cursors.Add(cursor);
            if (cursor is null) break;
        }
        return (pages, cursors);
    }

    private static string CtxJson(string method, JsonObject parameters) =>
        new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method, ["params"] = parameters }.ToJsonString();

    private static int? McpErrorCode(JsonObject? reply) => reply?["error"]?["code"]?.GetValue<int>();

    private static string McpErrorText(JsonObject? reply) => reply?["error"]?["message"]?.GetValue<string>() ?? "";

    private static async Task<(Guid OtherWorkspace, string Shared, string Workspace, string Other, string Personal)> McpContextSeedAsync(RunsFixture f)
    {
        var tag = Guid.CreateVersion7().ToString("N")[^8..];
        var s = (OtherWorkspace: Guid.CreateVersion7(), Shared: "mcpctx-shared-" + tag, Workspace: "mcpctx-ws-" + tag, Other: "mcpctx-other-" + tag, Personal: "mcpctx-own-" + tag);
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(McpContextSeedSql, conn);
        foreach (var (name, value) in new (string, object)[] { ("ws", f.Workspace), ("other", s.OtherWorkspace), ("erin", f.Erin), ("frank", f.Frank), ("shared", s.Shared),
            ("wsname", s.Workspace), ("othername", s.Other), ("own", s.Personal), ("deploy", McpDeployContent), ("slug", "mcpctx-" + tag),
            ("p1", Guid.CreateVersion7()), ("p2", Guid.CreateVersion7()), ("p3", Guid.CreateVersion7()), ("p4", Guid.CreateVersion7()) })
            cmd.Parameters.AddWithValue(name, value);
        await cmd.ExecuteNonQueryAsync();
        return s;
    }

    private const string McpContextSeedSql = """
        INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@other, @slug, 'MCP context other', now());
        INSERT INTO knowledge.context_packs (id, layer, workspace_id, owner_user_id, name, created_by, created_at, updated_at) VALUES
          (@p1, 'shared', NULL, NULL, @shared, @erin, now(), now()), (@p2, 'workspace', @ws, NULL, @wsname, @erin, now(), now()),
          (@p3, 'workspace', @other, NULL, @othername, @erin, now(), now()), (@p4, 'personal', @ws, @frank, @own, @frank, now(), now());
        INSERT INTO knowledge.context_items (id, pack_id, path, kind, title, summary, content, content_sha256, embed_status, created_at, updated_at)
        SELECT gen_random_uuid(), pack, path, kind, title, summary, content, encode(sha256(convert_to(content, 'UTF8')), 'hex'), status, now(), now()
        FROM (VALUES
          (@p1, 'skills/review/SKILL.md', 'skill', 'Review', 'Review code changes', 'Review checklist for pull requests: tests, naming, docs.', 'queued'),
          (@p1, 'rules/house.md', 'rule', 'House rules', 'House rules', 'Write commits in English.', 'queued'),
          (@p2, 'skills/deploy/SKILL.md', 'skill', 'Deploy', 'Roll out zeppelin harbour releases', @deploy, 'queued'),
          (@p2, 'agents/ops.md', 'agent', 'Ops', 'Operations agent', 'You run operations for the team.', 'queued'),
          (@p3, 'notes/secret.md', 'doc', 'Secret', 'Other workspace note', 'Zeppelin harbour secret of another workspace.', 'queued'),
          (@p4, 'skills/private/SKILL.md', 'skill', 'Private', 'Frank only', 'Zeppelin harbour private notes of Frank.', 'queued')
        ) AS v(pack, path, kind, title, summary, content, status)
        UNION ALL
        SELECT gen_random_uuid(), @p2, 'docs/page-' || lpad(n::text, 3, '0') || '.md', 'doc', 'Page ' || n, 'Filler page ' || n, 'Filler page ' || n,
          encode(sha256(convert_to('Filler page ' || n, 'UTF8')), 'hex'), 'ready', now(), now()
        FROM generate_series(1, 101) AS n;
        """;

    private static async Task McpContextCleanupAsync(RunsFixture f)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            DELETE FROM knowledge.context_chunks WHERE item_id IN (SELECT i.id FROM knowledge.context_items i JOIN knowledge.context_packs p ON p.id = i.pack_id WHERE p.name LIKE 'mcpctx-%');
            UPDATE knowledge.context_items SET deleted_at = now() WHERE pack_id IN (SELECT id FROM knowledge.context_packs WHERE name LIKE 'mcpctx-%') AND deleted_at IS NULL;
            UPDATE knowledge.context_packs SET deleted_at = now() WHERE name LIKE 'mcpctx-%' AND deleted_at IS NULL;
            """, conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
