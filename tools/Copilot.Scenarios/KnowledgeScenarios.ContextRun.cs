using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Knowledge.Context;
using Copilot.Modules.Knowledge.Context.Commands;
using Copilot.Modules.Knowledge.Context.Run;
using Copilot.Modules.Runs.Threads;
using Copilot.Security;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private static readonly ContextSettingsValues WideBudget = ContextSettingsValues.Default with { SharedTokens = 20_000, WorkspaceTokens = 20_000, PersonalTokens = 20_000 };

    private static IEnumerable<Scenario> ContextRunScenarios(RunsFixture f)
    {
        yield return new("knowledge_context_run_general_budget", () => RunGuarded(f, RunGeneralBudget));
        yield return new("knowledge_context_run_mcp_binding", () => RunGuarded(f, RunMcpBinding));
        yield return new("knowledge_context_run_tool_hint", () => RunGuarded(f, RunToolHint));
        yield return new("knowledge_context_run_joins_blocks", () => RunGuarded(f, RunJoinsBlocks));
        yield return new("knowledge_context_run_touches_items", () => RunGuarded(f, RunTouchesItems));
        yield return new("knowledge_context_run_agent_loop_injection", () => RunGuarded(f, RunAgentLoopInjection));
        yield return new("knowledge_context_chat_receives_context", () => RunGuarded(f, RunChatReceivesContext));
        yield return new("knowledge_context_run_settings_invalidate", () => RunGuarded(f, RunSettingsInvalidate));
    }

    private static async Task<string?> RunGuarded(RunsFixture f, Func<RunsFixture, List<Guid>, Task<string?>> body)
    {
        var packs = new List<Guid>();
        try { return await body(f, packs); }
        finally
        {
            await RunSettingsAsync(f, ContextSettingsValues.Default);
            foreach (var pack in packs) await f.As(f.Gina, m => m.Send(new DeleteContextPackCommand(pack)).AsTask(), instanceAdmin: true);
        }
    }

    private static async Task<string?> RunGeneralBudget(RunsFixture f, List<Guid> packs)
    {
        var ws = await WorkspaceAsync(f, "ctx-run");
        var tag = Guid.CreateVersion7().ToString("N")[..8];
        var shared = await RunPackAsync(f, packs, ContextLayers.Shared, null, "run-shared-" + tag, true);
        var target = await RunItemAsync(f, shared, "rules/zebrafinch.md", $"Zebrafinch{tag} rule: commit messages use gitmoji.");
        await RunItemAsync(f, shared, "rules/alpha.md", "Alpha rule: branches start from main and stay short lived.");
        await RunItemAsync(f, shared, "rules/omega.md", "Omega rule: never push to main without a review.");
        var work = await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "run-ws-" + tag, true);
        var workItem = await RunItemAsync(f, work, "team/deploy.md", "Deploy on Tuesdays only.");
        var stale = await RunItemAsync(f, work, "team/old.md", "Old practice nobody uses.");
        await ExecAsync(f.Connection, "UPDATE knowledge.context_items SET stale = true WHERE id = @id", ("id", stale.Item.Id));
        var mine = await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Personal, ws, "run-me-" + tag, true), "me/notes.md", "I prefer short answers.");
        var hidden = await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "run-off-" + tag, false), "off/manual.md", "Not injected.");
        await RunEmbedAllAsync(f);
        await RunSettingsAsync(f, WideBudget);
        var wide = await RunSourceAsync(f, ws, f.Gina, $"zebrafinch{tag}", ["context_get"], []);
        var total = RunSection(wide.Text, "Shared").Count;
        var line = RunSection(wide.Text, "Shared").FirstOrDefault(l => l.Contains(target.Uri, StringComparison.Ordinal)) ?? "";
        var smallest = RunSection(wide.Text, "Shared").Where(l => l != line).Min(ContextTokens.Estimate);
        var budget = ContextTokens.Estimate(line) + ContextTokens.Estimate(ContextBudget.More(total)) + smallest - 1;
        await RunSettingsAsync(f, WideBudget with { SharedTokens = budget });
        var tight = await RunSourceAsync(f, ws, f.Gina, $"zebrafinch{tag}", ["context_get"], []);
        var tightShared = RunSection(tight.Text, "Shared");
        return Expect(wide.Text.StartsWith("## Working context\n", StringComparison.Ordinal) && RunSection(wide.Text, "Workspace").Count > 0
                && RunSection(wide.Text, "Personal").Count > 0 && total >= 3, $"wide budget block:\n{wide.Text}")
            ?? Expect(wide.Text.Contains(workItem.Uri, StringComparison.Ordinal) && wide.Text.Contains(mine.Uri, StringComparison.Ordinal), "workspace/personal item missing")
            ?? Expect(!wide.Text.Contains(stale.Uri, StringComparison.Ordinal) && !wide.Text.Contains(hidden.Uri, StringComparison.Ordinal), "stale or non-auto item injected")
            ?? Expect(wide.ToolPatterns.SequenceEqual(["context_*"]) && wide.Attached.Contains(RunContext.General), $"patterns/attached {string.Join(',', wide.Attached)}")
            ?? Expect(tightShared.Count == 2 && tightShared[0] == line && tightShared[1] == ContextBudget.More(total - 1), $"tight shared:\n{string.Join('\n', tightShared)}")
            ?? Expect(tightShared.Sum(ContextTokens.Estimate) <= budget, $"shared lines exceed {budget}")
            ?? Expect(RunSection(tight.Text, "Workspace").Sum(ContextTokens.Estimate) <= WideBudget.WorkspaceTokens, "workspace lines exceed budget");
    }

    private static async Task<string?> RunMcpBinding(RunsFixture f, List<Guid> packs)
    {
        var ws = await WorkspaceAsync(f, "ctx-mcp");
        var server = "docs-" + Guid.CreateVersion7().ToString("N")[..8];
        var sharedBody = "Shared docs guide.\n\n" + string.Concat(Enumerable.Repeat("shared lookup detail ", 20));
        var workBody = "Workspace docs guide.\n\n" + string.Concat(Enumerable.Repeat("workspace lookup detail ", 20));
        var shared = await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Shared, null, server + "-s", false, server), "guide/shared.md", sharedBody);
        var work = await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, server + "-w", false, server), "guide/work.md", workBody);
        string[] tools = [server + "__lookup"];
        var full = await RunSourceAsync(f, ws, f.Gina, "docs guide", tools, [RunContext.General]);
        await RunSettingsAsync(f, ContextSettingsValues.Default with { McpTokens = 200 });
        var index = await RunSourceAsync(f, ws, f.Gina, "docs guide", tools, [RunContext.General]);
        var again = await RunSourceAsync(f, ws, f.Gina, "docs guide", tools, [RunContext.General, RunContext.Mcp(server)]);
        var other = await RunSourceAsync(f, ws, f.Gina, "docs guide", ["other__x", "plain_tool"], [RunContext.General]);
        var anonymous = await f.Get<IRunContextSource>().GetAsync(new RunContextRequest(new ProviderScope(ws, null), "docs", tools, []), CancellationToken.None);
        var heading = $"## Context for MCP server \"{server}\"";
        return Expect(full.Text.StartsWith(heading + "\n", StringComparison.Ordinal) && full.Text.Contains(sharedBody.TrimEnd(), StringComparison.Ordinal)
                && full.Text.Contains(workBody.TrimEnd(), StringComparison.Ordinal), $"full block:\n{full.Text}")
            ?? Expect(full.Text.IndexOf(shared.Uri, StringComparison.Ordinal) < full.Text.IndexOf(work.Uri, StringComparison.Ordinal), "shared item not before workspace item")
            ?? Expect(full.Attached.SequenceEqual([RunContext.Mcp(server)]) && full.ToolPatterns.SequenceEqual(["context_*"]), $"attached {string.Join(',', full.Attached)}")
            ?? Expect(index.Text.StartsWith(heading + "\n- context://", StringComparison.Ordinal) && !index.Text.Contains("lookup detail", StringComparison.Ordinal)
                && !index.Text.Contains("###", StringComparison.Ordinal), $"index block:\n{index.Text}")
            ?? Expect(index.Text.Split('\n').Skip(1).Sum(ContextTokens.Estimate) <= 200, "index block exceeds mcp_tokens")
            ?? Expect(again.Text.Length == 0 && again.Attached.Count == 0, $"attached server injected again: {again.Text}")
            ?? Expect(!other.Text.Contains("## Context for MCP server", StringComparison.Ordinal), $"unbound server injected: {other.Text}")
            ?? Expect(ReferenceEquals(anonymous, RunContext.Empty), "no user still produced context");
    }

    private static async Task<string?> RunToolHint(RunsFixture f, List<Guid> packs)
    {
        var ws = await WorkspaceAsync(f, "ctx-hint");
        await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "run-hint-" + Guid.CreateVersion7().ToString("N")[..8], true),
            "hint/a.md", "Hint item.");
        const string Sentence = "Read an item with context_get";
        var plain = await RunSourceAsync(f, ws, f.Gina, "hint", ["plain_tool"], []);
        var loader = await RunSourceAsync(f, ws, f.Gina, "hint", [ExpertTools.Load], []);
        var getter = await RunSourceAsync(f, ws, f.Gina, "hint", ["context_get"], []);
        return Expect(plain.Text.StartsWith("## Working context\nIndex of shared, workspace and personal context (summaries only).\n", StringComparison.Ordinal)
                && !plain.Text.Contains(Sentence, StringComparison.Ordinal), $"plain:\n{plain.Text}")
            ?? Expect(loader.Text.Contains(Sentence, StringComparison.Ordinal), $"tool_load:\n{loader.Text}")
            ?? Expect(getter.Text.Contains(Sentence, StringComparison.Ordinal), $"context_get:\n{getter.Text}");
    }

    private static async Task<string?> RunJoinsBlocks(RunsFixture f, List<Guid> packs)
    {
        var ws = await WorkspaceAsync(f, "ctx-join");
        var tag = Guid.CreateVersion7().ToString("N")[..8];
        var body = "Join doc.\n\n" + string.Concat(Enumerable.Repeat("joined block detail ", 40));
        await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "join-auto-" + tag, true), "join/auto.md", "Auto item.");
        await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "join-b-" + tag, false, "b-docs-" + tag), "join/b.md", body);
        await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "join-a-" + tag, false, "a-docs-" + tag), "join/a.md", body);
        await RunSettingsAsync(f, ContextSettingsValues.Default with { McpTokens = 100 });
        var result = await RunSourceAsync(f, ws, f.Gina, "joined", [$"b-docs-{tag}__x", $"a-docs-{tag}__y"], []);
        var blocks = result.Text.Split("\n\n");
        return Expect(blocks.Length == 3, $"blocks {blocks.Length}:\n{result.Text}")
            ?? Expect(blocks[0].StartsWith("## Working context\n", StringComparison.Ordinal), "general block not first")
            ?? Expect(blocks[1].StartsWith($"## Context for MCP server \"a-docs-{tag}\"\n- ", StringComparison.Ordinal), $"second block:\n{blocks[1]}")
            ?? Expect(blocks[2].StartsWith($"## Context for MCP server \"b-docs-{tag}\"\n- ", StringComparison.Ordinal), $"third block:\n{blocks[2]}")
            ?? Expect(!blocks[1].Contains("###", StringComparison.Ordinal) && !blocks[2].Contains("###", StringComparison.Ordinal), "index MCP block has layer headings")
            ?? Expect(result.Attached.SequenceEqual([RunContext.General, RunContext.Mcp("a-docs-" + tag), RunContext.Mcp("b-docs-" + tag)]),
                $"attached {string.Join(',', result.Attached)}");
    }

    private static async Task<string?> RunTouchesItems(RunsFixture f, List<Guid> packs)
    {
        var ws = await WorkspaceAsync(f, "ctx-touch");
        var tag = Guid.CreateVersion7().ToString("N")[..8];
        var used = await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "touch-auto-" + tag, true), "touch/a.md", "Touched item.");
        var bound = await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "touch-mcp-" + tag, false, "touch-" + tag), "touch/b.md", "Bound.");
        await ExecAsync(f.Connection, "UPDATE knowledge.context_items SET last_used_at = now() - interval '2 days', stale = (id = @bound) WHERE id IN (@used, @bound)",
            ("used", used.Item.Id), ("bound", bound.Item.Id));
        var started = TimeProvider.System.GetUtcNow().AddSeconds(-5);
        var result = await RunSourceAsync(f, ws, f.Gina, "touch", [$"touch-{tag}__x"], []);
        var rows = await RunItemStateAsync(f, used.Item.Id, bound.Item.Id);
        return Expect(result.Text.Contains(used.Uri, StringComparison.Ordinal) && result.Text.Contains(bound.Uri, StringComparison.Ordinal), $"items missing:\n{result.Text}")
            ?? Expect(rows.All(r => r.LastUsed >= started && !r.Stale), $"items not touched: {string.Join(", ", rows)}");
    }

    private static async Task<string?> RunAgentLoopInjection(RunsFixture f, List<Guid> packs)
    {
        var ws = await WorkspaceAsync(f, "ctx-loop");
        var tag = Guid.CreateVersion7().ToString("N")[..8];
        var server = "docs-" + tag;
        await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "loop-auto-" + tag, true), "loop/a.md", "Loop rule.");
        var docsBody = $"Docs pack body {tag}: lookup answers come from the handbook.";
        await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "loop-docs-" + tag, false, server), "loop/docs.md", docsBody);
        var docs = AIFunctionFactory.Create((string q) => "ok", server + "__lookup", "Look up docs");
        var load = new Dictionary<string, object?> { ["names"] = System.Text.Json.JsonDocument.Parse($"[\"{server}__lookup\"]").RootElement };
        var model = new ScriptedChatClient(ScriptedTurn.Call(ExpertTools.Load, "l1", load), ScriptedTurn.Call(ExpertTools.Load, "l2", load), ScriptedTurn.Say("ok"));
        var store = new InMemoryRunStore();
        var loop = new AgentLoop(model, new InMemoryAgentCatalog([new AgentDefinition("ctx", 1, "ctx", "Bạn là {{agent}}.", new JsonObject(), [], false,
                new AgentLimits(MaxSteps: 6), Dynamic: true)]),
            new ToolCatalog([docs, .. f.Get<IEnumerable<AITool>>().Where(t => t.Name.StartsWith("context_", StringComparison.Ordinal))]), [], [], store,
            new TemplateRenderer(), f.Get<IClock>(), null, f.Get<IRunContextSource>());
        var runId = Guid.CreateVersion7().ToString();
        var events = await Fixture.Collect(loop.RunAsync(new RunRequest("ctx", "t-" + tag, [new ChatMessage(ChatRole.User, "lookup handbook")], [], f.Gina.ToString(),
            ws.ToString(), runId), default));
        var results = events.OfType<ToolCallCompleted>().Select(e => e.ResultJson).ToList();
        var run = await store.LoadAsync(runId, CancellationToken.None);
        return Expect(model.Requests[0].Messages[0].Text.Contains("## Working context", StringComparison.Ordinal), $"system:\n{model.Requests[0].Messages[0].Text}")
            ?? Expect(results.Count == 2 && results[0].Contains("\"context\"", StringComparison.Ordinal) && results[0].Contains(docsBody, StringComparison.Ordinal),
                $"first tool_load: {results.FirstOrDefault()}")
            ?? Expect(!results[1].Contains("\"context\"", StringComparison.Ordinal), $"second tool_load: {results[1]}")
            ?? Expect(run?.LoadedTools.Contains("context_*") == true, $"loaded: {string.Join(',', run?.LoadedTools ?? [])}");
    }

    private static async Task<string?> RunChatReceivesContext(RunsFixture f, List<Guid> packs)
    {
        var tag = Guid.CreateVersion7().ToString("N")[..8];
        await RunItemAsync(f, await RunPackAsync(f, packs, ContextLayers.Workspace, f.Workspace, "chat-auto-" + tag, true), "chat/commit.md",
            "Quy ước commit: type(scope): emoji description.");
        await f.ChatAsync(f.Gina, new StartChatCommand(f.Workspace, "ops", null, null, "quy ước commit", []), ScriptedTurn.Say("ok"));
        var system = ((ScriptedChatClient)f.Model.Current).Requests[0].Messages[0].Text;
        return Expect(system.Contains("## Working context", StringComparison.Ordinal) && system.Contains("chat-auto-" + tag, StringComparison.Ordinal),
            $"system:\n{system}");
    }

    private static async Task<string?> RunSettingsInvalidate(RunsFixture f, List<Guid> packs)
    {
        var ws = await WorkspaceAsync(f, "ctx-settings");
        var pack = await RunPackAsync(f, packs, ContextLayers.Workspace, ws, "settings-" + Guid.CreateVersion7().ToString("N")[..8], true);
        foreach (var name in new[] { "a", "b", "c" }) await RunItemAsync(f, pack, $"set/{name}.md", $"Setting item {name}.");
        await RunSettingsAsync(f, WideBudget);
        var before = await RunSourceAsync(f, ws, f.Gina, "setting", [], []);
        var one = ContextTokens.Estimate(RunSection(before.Text, "Workspace").FirstOrDefault() ?? "") + ContextTokens.Estimate(ContextBudget.More(3));
        await RunSettingsAsync(f, WideBudget with { WorkspaceTokens = one });
        var after = await RunSourceAsync(f, ws, f.Gina, "setting", [], []);
        var lines = RunSection(after.Text, "Workspace");
        return Expect(RunSection(before.Text, "Workspace").Count == 3, $"before:\n{before.Text}")
            ?? Expect(lines.Count == 2 && lines[1] == ContextBudget.More(2) && lines.Sum(ContextTokens.Estimate) <= one, $"after:\n{after.Text}");
    }

    private static async Task<ContextPackView> RunPackAsync(RunsFixture f, List<Guid> packs, string layer, Guid? ws, string name, bool auto, string server = "")
    {
        var pack = await f.As(f.Gina, m => m.Send(new SaveContextPackCommand(null, layer, ws, name, "", "", auto, server)).AsTask(),
            instanceAdmin: layer == ContextLayers.Shared);
        packs.Add(pack.Pack.Id);
        return pack;
    }

    private static Task<ContextItemView> RunItemAsync(RunsFixture f, ContextPackView pack, string path, string content) =>
        f.As(f.Gina, m => m.Send(new SaveContextItemCommand(null, pack.Pack.Id, path, "", "", "", content)).AsTask(),
            instanceAdmin: pack.Pack.Layer == ContextLayers.Shared);

    private static Task RunSettingsAsync(RunsFixture f, ContextSettingsValues values) =>
        f.As(f.Gina, m => m.Send(new SetContextSettingsCommand(values)).AsTask(), instanceAdmin: true);

    private static async Task RunEmbedAllAsync(RunsFixture f)
    {
        while (await f.Get<ContextEmbedder>().EmbedNextAsync(CancellationToken.None)) { }
    }

    private static async Task<RunContext> RunSourceAsync(RunsFixture f, Guid ws, Guid user, string question, string[] tools, string[] attached) =>
        await f.Get<IRunContextSource>().GetAsync(new RunContextRequest(new ProviderScope(ws, user), question, tools, attached), CancellationToken.None);

    private static List<string> RunSection(string text, string heading) =>
        [.. text.Split('\n').SkipWhile(l => l != "### " + heading).Skip(1).TakeWhile(l => l.Length > 0 && !l.StartsWith('#'))];

    private static async Task<List<(DateTimeOffset LastUsed, bool Stale)>> RunItemStateAsync(RunsFixture f, params Guid[] ids)
    {
        await using var conn = new Npgsql.NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new Npgsql.NpgsqlCommand("SELECT coalesce(last_used_at, 'epoch'), stale FROM knowledge.context_items WHERE id = ANY(@ids)", conn);
        cmd.Parameters.AddWithValue("ids", ids);
        await using var reader = await cmd.ExecuteReaderAsync();
        var rows = new List<(DateTimeOffset, bool)>();
        while (await reader.ReadAsync()) rows.Add((reader.GetFieldValue<DateTimeOffset>(0), reader.GetBoolean(1)));
        return rows;
    }
}
