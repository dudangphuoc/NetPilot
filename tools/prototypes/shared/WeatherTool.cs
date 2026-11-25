using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;

namespace Copilot.Spikes;

public sealed record WeatherArgs(string City);

public sealed record WeatherResult(string City, int TemperatureC, string Sky);

[JsonSerializable(typeof(WeatherArgs))]
[JsonSerializable(typeof(WeatherResult))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public sealed partial class SpikeJson : JsonSerializerContext;

/// <summary>What the [AgentTool] generator will emit: an AIFunction subclass, no reflection (C-09).</summary>
public sealed class WeatherTool : AIFunction
{
    private static readonly JsonElement Schema = JsonDocument.Parse(
        """{"type":"object","properties":{"city":{"type":"string","description":"City name"}},"required":["city"]}""").RootElement.Clone();

    public static int Calls;

    public override string Name => "get_weather";

    public override string Description => "Current weather for a city";

    public override JsonElement JsonSchema => Schema;

    protected override ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref Calls);
        var city = arguments.TryGetValue("city", out var v) ? v?.ToString() ?? "?" : "?";
        if (v is JsonElement e && e.ValueKind == JsonValueKind.String) city = e.GetString()!;
        var result = new WeatherResult(city, 31, "sunny");
        return ValueTask.FromResult<object?>(JsonSerializer.SerializeToElement(result, SpikeJson.Default.WeatherResult));
    }
}
