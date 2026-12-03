namespace Copilot.Scenarios;

public sealed class Scenario(string name, Func<Task<string?>> body)
{
    public string Name => name;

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
