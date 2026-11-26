using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Agents.Definitions;
using Copilot.Modules.Agents.Templates;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

/// <summary>P1 1.4 agents: versioned manifests, templates as partials, database catalog in real runs.</summary>
public static partial class AgentScenarios
{
    public static IEnumerable<Scenario> All(ScratchDatabase db)
    {
        var f = new AgentsFixture(db);
        yield return new("agents_seed", async () => { await f.SeedAsync(); return null; });
        yield return new("agent_draft_publish_versions", () => Versions(f));
        yield return new("agent_validation", () => Validation(f));
        yield return new("agent_permissions_and_isolation", () => Permissions(f));
        yield return new("publish_checks_partials", () => Partials(f));
        yield return new("run_uses_db_agent_and_templates", () => RunWithTemplates(f));
        yield return new("builtin_agent_fallback_and_shadow", () => Builtins(f));
        yield return new("environments_pin_promote", () => Environments(f));
        foreach (var s in ToolScenarios(f)) yield return s;
    }

    private static AgentSpec Spec(string instructions, params string[] tools) => new(instructions, new JsonObject { ["team"] = "CSKH" }, tools);

    private static Task<int> Save(AgentsFixture f, string key, AgentSpec spec, Guid? who = null, Guid? ws = null) =>
        f.As(who ?? f.Carol, m => m.Send(new SaveAgentDraftCommand(ws ?? f.Workspace, key, "Hỗ trợ", "", spec)).AsTask());

    private static Task<int> Publish(AgentsFixture f, string key) => f.As(f.Carol, m => m.Send(new PublishAgentCommand(f.Workspace, key)).AsTask());

    private static async Task<string?> Versions(AgentsFixture f)
    {
        var v1 = await Save(f, "support", Spec("Phiên bản 1 cho {{team}}"));
        var again = await Save(f, "support", Spec("Phiên bản 1 sửa"));
        var p1 = await Publish(f, "support");
        var noDraft = await Throws<PreconditionException>(() => Publish(f, "support"));
        var v2 = await Save(f, "support", Spec("Phiên bản 2"));
        var live = await f.Catalog.GetAsync("support", f.Workspace, default);
        var draft = await f.Catalog.GetAsync("support@draft", f.Workspace, default);
        await Publish(f, "support");
        var latest = await f.Catalog.GetAsync("support", f.Workspace, default);
        var pinned = await f.Catalog.GetAsync("support@1", f.Workspace, default);
        var list = await f.As(f.Dave, m => m.Query(new ListAgentsQuery(f.Workspace)).AsTask());
        return Expect(v1 == 1 && again == 1 && p1 == 1 && v2 == 2, $"versions {v1},{again},{p1},{v2}")
            ?? Expect(noDraft?.Reason == "AGENT_NO_DRAFT", "publish without draft")
            ?? Expect(live?.Version == 1 && live.InstructionsTemplate == "Phiên bản 1 sửa", $"live before publish: v{live?.Version}")
            ?? Expect(draft?.Version == 2, "draft not reachable as key@draft")
            ?? Expect(latest?.Version == 2 && pinned?.InstructionsTemplate == "Phiên bản 1 sửa", "published v1 must stay unchanged")
            ?? Expect(list.Single(a => a.Key == "support") is { PublishedVersion: 2, DraftVersion: null }, "list versions");
    }

    private static async Task<string?> Validation(AgentsFixture f)
    {
        var badKey = await Throws<ValidationException>(() => Save(f, "Bad Key", Spec("x")));
        var badTool = await Throws<ValidationException>(() => Save(f, "a1", Spec("x", "ticket.update")));
        var badTemplate = await Throws<ValidationException>(() => Save(f, "a2", Spec("{{#if x}}chưa đóng")));
        var badSteps = await Throws<ValidationException>(() => Save(f, "a3", Spec("x") with { MaxSteps = 500 }));
        var badTier = await Throws<ValidationException>(() => Save(f, "a4", Spec("x") with { Tier = "gpt-5" }));
        return Expect(badKey?.Metadata.ContainsKey("key") == true, "key") ?? Expect(badTool?.Metadata.ContainsKey("tools") == true, "dotted tool name accepted")
            ?? Expect(badTemplate?.Metadata.ContainsKey("instructions") == true, "unclosed {{#if}} accepted")
            ?? Expect(badSteps?.Metadata.ContainsKey("max_steps") == true, "max_steps") ?? Expect(badTier?.Metadata.ContainsKey("tier") == true, "tier");
    }

    private static async Task<string?> Permissions(AgentsFixture f)
    {
        var viewer = await Throws<ForbiddenException>(() => Save(f, "x", Spec("x"), f.Dave));
        await Save(f, "secret", Spec("chỉ agents-ws"));
        var otherAdmin = await f.As(f.Dave, m => m.Query(new ListAgentsQuery(f.Other)).AsTask());
        var crossCatalog = await f.Catalog.GetAsync("secret@draft", f.Other, default);
        var outsider = await Throws<ForbiddenException>(() => f.As(f.Carol, m => m.Query(new ListAgentsQuery(f.Other)).AsTask()));
        return Expect(viewer is not null, "viewer saved an agent") ?? Expect(otherAdmin.Count == 0, "agents leaked to another workspace")
            ?? Expect(crossCatalog is null, "catalog crossed workspaces") ?? Expect(outsider is not null, "non-member listed agents");
    }

    private static async Task<string?> Partials(AgentsFixture f)
    {
        await Save(f, "persona-agent", Spec("{{> persona}}\nLuôn trả lời bằng tiếng Việt."));
        var missing = await Throws<PreconditionException>(() => Publish(f, "persona-agent"));
        var t1 = await f.As(f.Carol, m => m.Send(new SaveTemplateCommand(f.Workspace, "persona", "Bạn là trợ lý của đội {{team}}.")).AsTask());
        var t2 = await f.As(f.Carol, m => m.Send(new SaveTemplateCommand(f.Workspace, "persona", "Bạn là chuyên viên của đội {{team}}.")).AsTask());
        var published = await Publish(f, "persona-agent");
        var templates = await f.As(f.Dave, m => m.Query(new ListTemplatesQuery(f.Workspace)).AsTask());
        return Expect(missing?.Reason == "AGENT_TEMPLATE_INVALID", $"missing partial: {missing?.Reason}") ?? Expect(t1 == 1 && t2 == 2 && published == 1, "versions")
            ?? Expect(templates.Single(t => t.Key == "persona").Version == 2, "latest template");
    }

    private static async Task<string?> RunWithTemplates(AgentsFixture f)
    {
        var model = new ScriptedChatClient(ScriptedTurn.Say("Chào bạn."));
        var events = await Fixture.Collect(f.Loop(model).RunAsync(
            new RunRequest("persona-agent", "t-1", [new ChatMessage(ChatRole.User, "xin chào")], [], f.Carol.ToString(), f.Workspace.ToString()), default));
        var system = model.Requests[0].Messages[0].Text;
        var started = await f.Store.LoadAsync(events[0].RunId, default);
        return Expect(events.OfType<RunFinished>().Any(), "run did not finish")
            ?? Expect(system.StartsWith("Bạn là chuyên viên của đội CSKH.", StringComparison.Ordinal), $"system prompt: {system}")
            ?? Expect(started?.AgentVersion == 1, $"run version {started?.AgentVersion}");
    }

    private static async Task<string?> Builtins(AgentsFixture f)
    {
        var outside = await f.Catalog.GetAsync("hello", null, default);
        var inside = await f.Catalog.GetAsync("hello", f.Workspace, default);
        await Save(f, "hello", Spec("hello của workspace"));
        await Publish(f, "hello");
        var shadowed = await f.Catalog.GetAsync("hello", f.Workspace, default);
        var elsewhere = await f.Catalog.GetAsync("hello", f.Other, default);
        return Expect(outside?.Name == "built-in" && inside?.Name == "built-in", "built-in not found")
            ?? Expect(shadowed?.InstructionsTemplate == "hello của workspace", "workspace agent must shadow the built-in")
            ?? Expect(elsewhere?.Name == "built-in", "shadow leaked to another workspace");
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }
}
