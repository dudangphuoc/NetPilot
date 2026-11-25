using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Tools;

/// <summary>Source-generated JSON for tool arguments and results.</summary>
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(WeatherReport))]
[JsonSerializable(typeof(ClockReading))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public sealed partial class ToolsJson : JsonSerializerContext
{
    /// <summary>Relaxed escaping so results keep Vietnamese readable for the model and traces.</summary>
    public static JsonSerializerOptions Relaxed { get; } =
        new ToolsJson(new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }).Options;
}
