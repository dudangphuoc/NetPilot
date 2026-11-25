namespace Copilot.Scenarios;

/// <summary>A named acceptance scenario; a thrown exception or false check fails it with a detail.</summary>
public sealed class Scenario(string name, Func<Task<string?>> body)
{
    public async Task<ScenarioResult> RunAsync()
    {
        try
        {
            var failure = await body();
            return new ScenarioResult(name, failure is null, failure ?? "");
        }
        catch (Exception e)
        {
            return new ScenarioResult(name, false, $"{e.GetType().Name}: {e.Message}");
        }
    }
}
