using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

/// <summary>Tools used by the scenarios: read-only, side-effect, denied and slow.</summary>
public static class SampleTools
{
    public static int Closed;

    public static IEnumerable<AITool> All()
    {
        yield return AIFunctionFactory.Create((string city) => new Weather(city, 31), "weather_get", "Weather for a city", ScenarioJson.Default.Options);
        yield return AIFunctionFactory.Create((string id, string note) => { Closed++; return new TicketResult(id, "closed", note); },
            new AIFunctionFactoryOptions { Name = "ticket_close", Description = "Close a ticket", SerializerOptions = ScenarioJson.Default.Options, AdditionalProperties = SideEffect });
        yield return AIFunctionFactory.Create((string id) => new TicketResult(id, "deleted", ""),
            new AIFunctionFactoryOptions { Name = "ticket_delete", Description = "Delete a ticket", SerializerOptions = ScenarioJson.Default.Options, AdditionalProperties = SideEffect });
        yield return AIFunctionFactory.Create(async (CancellationToken ct) => { await Task.Delay(5000, ct); return "late"; }, "slow_wait", "Never answers in time", ScenarioJson.Default.Options);
        yield return AIFunctionFactory.Create(async (string city, CancellationToken ct) => { await Task.Delay(400, ct); return new Weather(city, 30); },
            "weather_slow", "Weather after 400 ms", ScenarioJson.Default.Options);
    }

    private static Dictionary<string, object?> SideEffect => new() { [ToolMetadata.SideEffectKey] = true };
}
