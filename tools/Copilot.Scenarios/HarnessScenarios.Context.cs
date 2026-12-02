using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class HarnessScenarios
{
    private const string GeneralBlock = "## Working context\nIndex of shared, workspace and personal context (summaries only).\n### Shared\n- context://shared/a.md [skill] a — b";

    private sealed class FakeContextSource(Func<RunContextRequest, RunContext> answer) : IRunContextSource
    {
        public List<RunContextRequest> Requests { get; } = [];

        public ValueTask<RunContext> GetAsync(RunContextRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return ValueTask.FromResult(answer(request));
        }
    }

    private static IEnumerable<Scenario> ContextScenarios()
    {
        yield return new("harness_context_appended_to_instructions", ContextAppended);
        yield return new("harness_context_on_tool_load", ContextOnToolLoad);
        yield return new("harness_context_tool_names_and_max_loaded", ContextToolNamesAndMaxLoaded);
        yield return new("harness_context_source_failure_ignored", ContextSourceFailure);
        yield return new("harness_context_absent_source_unchanged", ContextAbsentSource);
    }

    private static RunContext GeneralOnly(RunContextRequest r) =>
        r.Attached.Contains(RunContext.General) ? RunContext.Empty : new(GeneralBlock, [RunContext.General], ["context_*"]);

    private static AgentLoop ContextLoop(IChatClient model, IRunStore store, bool dynamic, IRunContextSource? source, IEnumerable<ToolPlugin>? plugins = null)
    {
        var tools = SampleTools.All().Append(AIFunctionFactory.Create((string city) => new Weather(city, 20), "docs__lookup", "Docs lookup", ScenarioJson.Default.Options));
        return new(model, new InMemoryAgentCatalog([new("auto", 1, "Copilot", "Bạn là {{agent}}.", [], dynamic ? [] : ["weather_*"], true, new(), Dynamic: dynamic)]),
            new ToolCatalog(tools, [], plugins), [new SideEffectApproval()], [], store, new TemplateRenderer(), new Copilot.Security.SystemClock(TimeProvider.System),
            null, source);
    }

    private static async Task<(List<RunEvent> Events, RunCheckpoint? Run, ScriptedChatClient Model)> RunContextCase(bool dynamic, IRunContextSource? source,
        string question = "xin chào", IEnumerable<ToolPlugin>? plugins = null, params ScriptedTurn[] turns)
    {
        var model = new ScriptedChatClient(turns.Length == 0 ? [ScriptedTurn.Say("ok")] : turns);
        var store = new InMemoryRunStore();
        var events = await Fixture.Collect(ContextLoop(model, store, dynamic, source, plugins)
            .RunAsync(new RunRequest("auto", "t", [new ChatMessage(ChatRole.User, question)], [], "6f9619ff-8b86-4011-b42d-00c04fc964ff"), default));
        return (events, await store.LoadAsync(events.OfType<RunStarted>().Single().RunId, default), model);
    }

    private static async Task<string?> ContextAppended()
    {
        var (_, _, plain) = await RunContextCase(true, null);
        var source = new FakeContextSource(GeneralOnly);
        var (events, run, model) = await RunContextCase(true, source);
        var system = model.Requests[0].Messages[0].Text;
        var expected = plain.Requests[0].Messages[0].Text + "\n\n" + GeneralBlock;
        var request = source.Requests.Single();
        return Expect(system == expected, $"system '{system}'")
            ?? Expect(model.Requests[0].Messages.Count(m => m.Role == ChatRole.System) == 1, "one system message")
            ?? Expect(request.Question == "xin chào" && request.Attached.Count == 0 && request.Scope.UserId is not null, "request question/attached/scope")
            ?? Expect(run?.AttachedContexts.SequenceEqual([RunContext.General]) == true, $"attached: {string.Join(',', run?.AttachedContexts ?? [])}")
            ?? Expect(run?.LoadedTools.Contains("context_*") == true, $"loaded: {string.Join(',', run?.LoadedTools ?? [])}")
            ?? Expect(Last<RunFinished>(events).Reason == "completed", "not completed");
    }

    private static async Task<string?> ContextOnToolLoad()
    {
        const string docs = "## Context for MCP server \"docs\"\n### Guide (context://workspace/guide.md)\nUse v2.";
        var source = new FakeContextSource(r => r.ToolNames.Contains("docs__lookup") ? new(docs, [RunContext.Mcp("docs")], []) : GeneralOnly(r));
        var (events, run, model) = await RunContextCase(true, source, "tra cứu tài liệu", null,
            ScriptedTurn.Call(ExpertTools.Load, "l1", new Dictionary<string, object?> { ["names"] = System.Text.Json.JsonDocument.Parse("""["docs__lookup"]""").RootElement }),
            ScriptedTurn.Say("ok"));
        var result = JsonNode.Parse(events.OfType<ToolCallCompleted>().Single(e => e.CallId == "l1").ResultJson)!.AsObject();
        var second = source.Requests.Count == 2 ? source.Requests[1] : null;
        return Expect(source.Requests.Count == 2, $"source calls: {source.Requests.Count}")
            ?? Expect(result["context"]?.GetValue<string>() == docs, $"tool_load result: {result.ToJsonString()}")
            ?? Expect(second is not null && second.ToolNames.Contains("docs__lookup") && second.Attached.Contains(RunContext.General), "second request")
            ?? Expect(second is not null && second.Question == "tra cứu tài liệu", "second question")
            ?? Expect(run?.AttachedContexts.SequenceEqual([RunContext.General, RunContext.Mcp("docs")]) == true, $"attached: {string.Join(',', run?.AttachedContexts ?? [])}")
            ?? Expect(!model.Requests[1].Messages[0].Text.Contains("docs", StringComparison.Ordinal), "tool_load context must not change the system message")
            ?? Expect(Last<RunFinished>(events).Reason == "completed", "not completed");
    }

    private static async Task<string?> ContextToolNamesAndMaxLoaded()
    {
        var fixedSource = new FakeContextSource(GeneralOnly);
        var (_, fixedRun, _) = await RunContextCase(false, fixedSource);
        var dynamicSource = new FakeContextSource(GeneralOnly);
        await RunContextCase(true, dynamicSource);
        var full = Enumerable.Range(0, ExpertTools.MaxLoaded).Select(i => new ToolPlugin($"p{i}", $"P{i}", "filler", [$"p{i}_*"], ["đầy"])).ToList();
        var fullSource = new FakeContextSource(GeneralOnly);
        var (fullEvents, fullRun, _) = await RunContextCase(true, fullSource, "kho đầy", full, ScriptedTurn.Say("a"), ScriptedTurn.Say("b"));
        var fixedNames = fixedSource.Requests.Single().ToolNames;
        return Expect(!fixedNames.Contains(ExpertTools.Load) && fixedNames.Contains("weather_get"), $"fixed agent tool names: {string.Join(',', fixedNames)}")
            ?? Expect(fixedRun?.LoadedTools.Count == 0, "fixed agent must not load context tools")
            ?? Expect(dynamicSource.Requests.Single().ToolNames.Contains(ExpertTools.Load), "dynamic agent must offer tool_load")
            ?? Expect(!fullSource.Requests.Single().ToolNames.Contains(ExpertTools.Load), "full agent must not offer tool_load")
            ?? Expect(fullRun?.LoadedTools.Count == ExpertTools.MaxLoaded && !fullRun.LoadedTools.Contains("context_*"), $"full loaded: {fullRun?.LoadedTools.Count}")
            ?? Expect(fullRun?.AttachedContexts.Contains(RunContext.General) == true, "full run still attaches")
            ?? Expect(Last<RunFinished>(fullEvents).Reason == "completed", "full run not completed");
    }

    private static async Task<string?> ContextSourceFailure()
    {
        var (_, _, plain) = await RunContextCase(true, null);
        var source = new FakeContextSource(_ => throw new InvalidOperationException("context store down"));
        var (events, run, model) = await RunContextCase(true, source);
        return Expect(source.Requests.Count == 1, "source not called")
            ?? Expect(model.Requests[0].Messages[0].Text == plain.Requests[0].Messages[0].Text, $"system changed: {model.Requests[0].Messages[0].Text}")
            ?? Expect(run?.AttachedContexts.Count == 0, "attached after failure")
            ?? Expect(Last<RunFinished>(events).Reason == "completed", "not completed");
    }

    private static async Task<string?> ContextAbsentSource()
    {
        var (events, run, model) = await RunContextCase(true, null);
        var old = JsonNode.Parse(CheckpointJson.Serialize(run!))!.AsObject();
        var hadField = old.Remove("attachedContexts");
        var restored = CheckpointJson.Deserialize(old.ToJsonString());
        return Expect(model.Requests[0].Messages[0].Text == "Bạn là Copilot.", $"system '{model.Requests[0].Messages[0].Text}'")
            ?? Expect(run?.AttachedContexts.Count == 0, "attached without source")
            ?? Expect(hadField && restored.AttachedContexts.Count == 0 && restored.RunId == run!.RunId, "old checkpoint without attachedContexts")
            ?? Expect(Last<RunFinished>(events).Reason == "completed", "not completed");
    }
}
