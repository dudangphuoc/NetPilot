using Copilot.Harness;
using Copilot.Harness.Testing;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

/// <summary>Acceptance scenarios for the P1 1.1 core loop (cookbook 50/01).</summary>
public static partial class HarnessScenarios
{
    public static IEnumerable<Scenario> All(string? promptsRoot)
    {
        yield return new("text_only_run", TextOnly);
        yield return new("expert_loads_tools_in_loop", ExpertLoadsToolsInLoop);
        yield return new("expert_preloads_from_message", ExpertPreloadsFromMessage);
        yield return new("expert_route_and_required_tool_check", ExpertRouteAndCheck);
        yield return new("plugin_tools_match_catalog", PluginToolsMatchCatalog);
        yield return new("eval_runner_checks_criteria", EvalRunnerChecksCriteria);
        yield return new("eval_tool_criteria_history_and_decision", EvalToolCriteria);
        yield return new("prompt_snapshot_survives_template_edit", PromptSnapshotSurvivesTemplateEdit);
        yield return new("read_only_tool_runs_without_approval", ReadOnlyTool);
        yield return new("side_effect_waits_then_approved", ApprovalApproved);
        yield return new("side_effect_rejected_tool_not_called", ApprovalRejected);
        yield return new("approver_edits_arguments", ApprovalEditsArgs);
        yield return new("denied_tool_returns_error_to_model", DeniedTool);
        yield return new("client_tool_round_trip", ClientTool);
        yield return new("parallel_calls_one_tool_message", ParallelCalls);
        yield return new("read_only_tools_run_together_in_order", ReadOnlyTogether);
        yield return new("resume_after_restart_from_checkpoint", ResumeAfterRestart);
        yield return new("max_steps_stops_loop", MaxSteps);
        yield return new("tool_timeout_is_reported", ToolTimeout);
        yield return new("provider_error_fails_run", ProviderError);
        yield return new("unknown_agent_fails", UnknownAgent);
        yield return new("resume_requires_suspended_run", ResumeNotSuspended);
        yield return new("template_subset", TemplateScenarios.Subset);
        if (promptsRoot is not null) yield return new("agentic_assistant_templates_render", () => TemplateScenarios.RenderLibrary(promptsRoot));
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;

    private static T Last<T>(List<RunEvent> events) where T : RunEvent => events.OfType<T>().Last();

    private static async Task<string?> TextOnly()
    {
        var f = new Fixture(new ScriptedChatClient(ScriptedTurn.Say("Xin ", "chào")));
        var events = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("chào"), default));
        var text = string.Concat(events.OfType<TextDelta>().Select(e => e.Delta));
        var system = f.Model.Requests[0].Messages[0].Text;
        return Expect(text == "Xin chào", $"text '{text}'")
            ?? Expect(system == "Bạn là trợ lý thử.", $"system '{system}'")
            ?? Expect(Last<RunFinished>(events) is { Reason: "completed", InputTokens: 10, OutputTokens: 5 }, "finish/usage")
            ?? Expect(events.Select(e => e.Seq).SequenceEqual(Enumerable.Range(1, events.Count).Select(i => (long)i)), "seq not 1..n");
    }

    private static async Task<string?> ReadOnlyTool()
    {
        var f = new Fixture(new ScriptedChatClient(ScriptedTurn.Call("weather_get", "c1", Args("city", "Huế")), ScriptedTurn.Say("31 độ")));
        var events = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("thời tiết Huế"), default));
        var result = events.OfType<ToolCallCompleted>().Single();
        var toolMessage = f.Model.Requests[1].Messages.Last();
        return Expect(!result.IsError && result.ResultJson.Contains("\"Huế\""), $"result {result.ResultJson}")
            ?? Expect(toolMessage.Role == ChatRole.Tool && toolMessage.Contents.OfType<FunctionResultContent>().Single().CallId == "c1", "tool message")
            ?? Expect(!events.OfType<ApprovalRequested>().Any(), "unexpected approval")
            ?? Expect(Last<RunFinished>(events).Reason == "completed", "not completed");
    }

    private static Dictionary<string, object?> Args(params string[] kv)
    {
        var d = new Dictionary<string, object?>();
        for (var i = 0; i < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
        return d;
    }
}
