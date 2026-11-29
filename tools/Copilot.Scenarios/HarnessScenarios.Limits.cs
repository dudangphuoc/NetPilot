using System.Diagnostics;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class HarnessScenarios
{
    private static async Task<string?> ParallelCalls()
    {
        var calls = ScriptedTurn.CallMany(new FunctionCallContent("w1", "weather_get", Args("city", "Huế")), new FunctionCallContent("t1", "ticket_close", Args("id", "T-9", "note", "")));
        var f = new Fixture(new ScriptedChatClient(calls, ScriptedTurn.Say("xong")));
        var first = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("hai việc"), default));
        var approval = first.OfType<ApprovalRequested>().Single();
        await Fixture.Collect(f.Loop.ResumeAsync(new(approval.RunId, [new(approval.ApprovalId, true, "lead")], []), default));
        var toolMessages = f.Model.Requests[1].Messages.Where(m => m.Role == ChatRole.Tool).ToList();
        return Expect(first.OfType<ToolCallCompleted>().Count() == 1, "read-only call should run before suspend")
            ?? Expect(toolMessages.Count == 1 && toolMessages[0].Contents.OfType<FunctionResultContent>().Count() == 2, $"tool messages {toolMessages.Count}");
    }

    private static async Task<string?> ReadOnlyTogether()
    {
        var calls = ScriptedTurn.CallMany(new FunctionCallContent("a", "weather_slow", Args("city", "Huế")),
            new FunctionCallContent("b", "weather_get", Args("city", "Vinh")), new FunctionCallContent("c", "weather_slow", Args("city", "Hội An")));
        var f = new Fixture(new ScriptedChatClient(calls, ScriptedTurn.Say("xong")));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var events = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("ba nơi"), default));
        var elapsed = watch.ElapsedMilliseconds;
        var done = string.Join(",", events.OfType<ToolCallCompleted>().Select(e => e.CallId));
        var sent = f.Model.Requests[1].Messages.Single(m => m.Role == ChatRole.Tool).Contents.OfType<FunctionResultContent>();
        return Expect(elapsed < 750, $"three read-only calls took {elapsed} ms (two of 400 ms should overlap)")
            ?? Expect(done == "a,b,c", $"completion order {done}")
            ?? Expect(string.Join(",", sent.Select(r => r.CallId)) == "a,b,c" && sent.All(r => r.Result is not null), "tool message order / results");
    }

    private static async Task<string?> ResumeAfterRestart()
    {
        var before = new Fixture(CloseScript());
        var first = await Fixture.Collect(before.Loop.RunAsync(Fixture.Ask("đóng T-1"), default));
        var approval = first.OfType<ApprovalRequested>().Single();
        var after = new Fixture(new ScriptedChatClient(ScriptedTurn.Say("Đã xử lý sau khởi động lại")));
        var loop = new AgentLoop(after.Model, new InMemoryAgentCatalog([new("demo", 1, "trợ lý thử", "x", [], ["ticket_*"], true, new())]),
            new ToolCatalog(SampleTools.All()), [new SideEffectApproval()], [], before.Store, new TemplateRenderer(), new Copilot.Security.SystemClock(TimeProvider.System));
        var second = await Fixture.Collect(loop.ResumeAsync(new(approval.RunId, [new(approval.ApprovalId, true, "lead")], []), default));
        var history = after.Model.Requests[0].Messages;
        return Expect(Last<RunFinished>(second).Reason == "completed", "not completed")
            ?? Expect(history.Count == 4 && history[0].Role == ChatRole.System && history[2].Contents.OfType<FunctionCallContent>().Any(), $"history {history.Count}");
    }

    private static async Task<string?> MaxSteps()
    {
        var loopTurns = Enumerable.Range(0, 5).Select(i => ScriptedTurn.Call("weather_get", $"c{i}", Args("city", "Huế"))).ToArray();
        var f = new Fixture(new ScriptedChatClient(loopTurns), new AgentLimits(MaxSteps: 2));
        var events = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("lặp"), default));
        return Expect(Last<RunFinished>(events).Reason == "max_steps", "not max_steps") ?? Expect(f.Model.Requests.Count == 2, $"model calls {f.Model.Requests.Count}");
    }

    private static async Task<string?> ToolTimeout()
    {
        var f = new Fixture(new ScriptedChatClient(ScriptedTurn.Call("slow_wait", "c1"), ScriptedTurn.Say("chậm")), new AgentLimits(ToolTimeoutSeconds: 1));
        var sw = Stopwatch.StartNew();
        var events = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("chờ"), default));
        var result = events.OfType<ToolCallCompleted>().Single();
        return Expect(result.IsError && result.ResultJson.Contains("TOOL_TIMEOUT"), result.ResultJson) ?? Expect(sw.ElapsedMilliseconds < 3000, $"took {sw.ElapsedMilliseconds} ms");
    }

    private static async Task<string?> ProviderError()
    {
        var model = new ScriptedChatClient(ScriptedTurn.Say("x")) { FailNext = new HttpRequestException("connection refused") };
        var events = await Fixture.Collect(new Fixture(model).Loop.RunAsync(Fixture.Ask("chào"), default));
        return Expect(Last<RunFailed>(events) is { Code: "PROVIDER_UNAVAILABLE" }, "no PROVIDER_UNAVAILABLE");
    }

    private static async Task<string?> UnknownAgent()
    {
        var f = new Fixture(new ScriptedChatClient());
        var events = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("x") with { Agent = "nobody" }, default));
        return Expect(Last<RunFailed>(events).Code == "AGENT_NOT_FOUND", "no AGENT_NOT_FOUND") ?? Expect(f.Model.Requests.Count == 0, "model called");
    }

    private static async Task<string?> ResumeNotSuspended()
    {
        var f = new Fixture(new ScriptedChatClient(ScriptedTurn.Say("ok")));
        var events = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("x"), default));
        var again = await Fixture.Collect(f.Loop.ResumeAsync(new(events[0].RunId, [], []), default));
        return Expect(again.Single() is RunFailed { Code: "RUN_NOT_SUSPENDED" }, "resumed a completed run");
    }
}
