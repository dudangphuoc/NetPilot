using Copilot.Harness.Testing;
using Copilot.Modules.Evals.Cases;
using Copilot.Modules.Evals.Persistence;
using Copilot.Modules.Evals.Running;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace Copilot.Scenarios;

public static partial class HarnessScenarios
{
    private static async Task<string?> EvalRunnerChecksCriteria()
    {
        var good = new Fixture(new ScriptedChatClient(ScriptedTurn.Call("weather_get", "w1", Args("city", "Huế")), ScriptedTurn.Say("Huế ", "31 độ")));
        var bad = new Fixture(new ScriptedChatClient(ScriptedTurn.Say("The weather is nice")));
        var criteria = EvalsJson.Write(new EvalCriteria(["31 độ"], ["The weather"], ["weather_get"]));
        var c = new CaseRow(Guid.NewGuid(), "thời tiết", "demo", "Thời tiết Huế?", criteria, null, TimeProvider.System.GetUtcNow(), "default", "[]");
        var pass = await Runner(good).RunCaseAsync(c, Guid.NewGuid(), Guid.NewGuid());
        var fail = await Runner(bad).RunCaseAsync(c, Guid.NewGuid(), Guid.NewGuid());
        var input = good.Model.Requests[0].Messages.Last(m => m.Role == ChatRole.User).Text;
        return Expect(pass.Passed && pass.ToolsCalled.SequenceEqual(["weather_get"]) && pass.Answer == "Huế 31 độ", $"pass case: {string.Join(';', pass.Failures)}")
            ?? Expect(!fail.Passed && fail.Failures.Length == 3, $"fail case failures: {string.Join(';', fail.Failures)}")
            ?? Expect(input == "Thời tiết Huế?", "case input not sent")
            ?? Expect(DefaultSuite.Cases.Length == 10 && DefaultSuite.Cases.All(x => x.Criteria.Contains.Length + x.Criteria.Tools.Length + x.Criteria.NotContains.Length > 0),
                "starter suite must have 10 cases with criteria");
    }

    /// <summary>C-50: history reaches the model; extra / missed decisions; argument rules accept accented or plain
    /// names; the tool suite has 30 cases, each with a tool rule.</summary>
    private static async Task<string?> EvalToolCriteria()
    {
        var history = EvalsJson.Write(["Chào", "Chào bạn, mình giúp gì được?"]);
        var none = EvalsJson.Write(new EvalCriteria([], [], [], NoTools: true));
        var withArgs = EvalsJson.Write(new EvalCriteria([], [], ["weather_get"], Args: ["weather_get: Huế|Hue"]));
        var chatty = new Fixture(new ScriptedChatClient(ScriptedTurn.Call("weather_get", "w1", Args("city", "Hue")), ScriptedTurn.Say("Nắng.")));
        var quiet = new Fixture(new ScriptedChatClient(ScriptedTurn.Say("Huế đang nắng.")));
        var noneCase = new CaseRow(Guid.NewGuid(), "cảm ơn", "demo", "Cảm ơn", none, null, TimeProvider.System.GetUtcNow(), "tools", history);
        var argsCase = noneCase with { Name = "thời tiết", Input = "Thời tiết Huế?", Criteria = withArgs, History = "[]" };
        var extra = await Runner(chatty).RunCaseAsync(noneCase, Guid.NewGuid(), Guid.NewGuid(), "", 2);
        var sent = chatty.Model.Requests[0].Messages.Where(m => m.Role != ChatRole.System).Select(m => (m.Role, m.Text)).ToList();
        var argsOk = await Runner(new Fixture(new ScriptedChatClient(ScriptedTurn.Call("weather_get", "w1", Args("city", "Hue")), ScriptedTurn.Say("Nắng."))))
            .RunCaseAsync(argsCase, Guid.NewGuid(), Guid.NewGuid());
        var missed = await Runner(quiet).RunCaseAsync(argsCase, Guid.NewGuid(), Guid.NewGuid());
        var names = ToolSuite.Cases.Select(x => x.Name).ToHashSet();
        return Expect(sent.Count == 3 && sent[0] == (ChatRole.User, "Chào") && sent[1].Role == ChatRole.Assistant && sent[2].Text == "Cảm ơn",
                $"history not sent in order: {sent.Count}")
            ?? Expect(!extra.Passed && extra.Decision == "extra" && extra.Repeat == 2 && extra.Steps == 2 && extra.Arguments is [var a] && a.StartsWith("weather_get "),
                $"extra: {extra.Decision} steps={extra.Steps} {string.Join(';', extra.Failures)}")
            ?? Expect(argsOk.Passed && argsOk.Decision == "ok", $"args rule: {string.Join(';', argsOk.Failures)}")
            ?? Expect(!missed.Passed && missed.Decision == "missed", $"missed: {missed.Decision}")
            ?? Expect(ToolSuite.Cases.Length == 30 && names.Count == 30 && ToolSuite.Cases.All(x => x.Criteria.Tools.Length > 0 || x.Criteria.NoTools),
                "tool suite: 30 uniquely named cases, each with a tool rule")
            ?? Expect(EvalCheck.ParseArg("get_weather: Huế | Hue") is ("get_weather", ["Huế", "Hue"]), "argument rule parsing");
    }

    private static EvalRunner Runner(Fixture f) => new(f.Loop, null!, new Copilot.Security.SystemClock(TimeProvider.System), NullLogger<EvalRunner>.Instance);
}
