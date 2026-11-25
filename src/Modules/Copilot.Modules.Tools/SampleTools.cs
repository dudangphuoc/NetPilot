using Copilot.Security;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tools;

/// <summary>Sample read-only tools for the hello harness.</summary>
public static class SampleTools
{
    public static AIFunction Weather() => AIFunctionFactory.Create(
        (string city) => new WeatherReport(city, 31, "sunny"),
        "get_weather",
        "Current weather for a city (sample data)",
        ToolsJson.Relaxed);

    public static AIFunction Clock(IClock clock) => AIFunctionFactory.Create(
        () => new ClockReading(clock.UtcNow.ToString("O")),
        "get_utc_now",
        "Current UTC date and time",
        ToolsJson.Relaxed);
}
