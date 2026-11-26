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
        var c = new CaseRow(Guid.NewGuid(), "thời tiết", "demo", "Thời tiết Huế?", criteria, null, TimeProvider.System.GetUtcNow());
        var pass = await Runner(good).RunCaseAsync(c, Guid.NewGuid(), Guid.NewGuid());
        var fail = await Runner(bad).RunCaseAsync(c, Guid.NewGuid(), Guid.NewGuid());
        var input = good.Model.Requests[0].Messages.Last(m => m.Role == ChatRole.User).Text;
        return Expect(pass.Passed && pass.ToolsCalled.SequenceEqual(["weather_get"]) && pass.Answer == "Huế 31 độ", $"pass case: {string.Join(';', pass.Failures)}")
            ?? Expect(!fail.Passed && fail.Failures.Length == 3, $"fail case failures: {string.Join(';', fail.Failures)}")
            ?? Expect(input == "Thời tiết Huế?", "case input not sent")
            ?? Expect(DefaultSuite.Cases.Length == 10 && DefaultSuite.Cases.All(x => x.Criteria.Contains.Length + x.Criteria.Tools.Length + x.Criteria.NotContains.Length > 0),
                "starter suite must have 10 cases with criteria");
    }

    private static EvalRunner Runner(Fixture f) => new(f.Loop, null!, new Copilot.Security.SystemClock(TimeProvider.System), NullLogger<EvalRunner>.Instance);
}
