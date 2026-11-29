using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Tools;

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(WeatherReport))]
[JsonSerializable(typeof(ClockReading))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public sealed partial class ToolsJson : JsonSerializerContext
{
    public static JsonSerializerOptions Relaxed { get; } =
        new ToolsJson(new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }).Options;
}
