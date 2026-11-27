using Copilot.Modules.Runs.Status;

namespace Copilot.Scenarios;

public static partial class RunScenarios
{
    /// <summary>C-38: public status without sign-in; counts include this suite's runs; 24 hourly values.</summary>
    private static async Task<string?> PublicStatus(RunsFixture f)
    {
        var s = await f.Anonymous(m => m.Query(new GetPublicStatusQuery()).AsTask());
        return Expect(s.Operational, "not operational")
            ?? Expect(s.Runs > 0 && s.ToolCalls > 0 && s.ActiveUsers > 0, $"runs {s.Runs}, tool calls {s.ToolCalls}, users {s.ActiveUsers}")
            ?? Expect(s.RunsByHour.Count == 24 && s.RunsByHour[^1] > 0, $"hours {s.RunsByHour.Count}, last {s.RunsByHour.LastOrDefault()}");
    }
}
