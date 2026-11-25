using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Harness;

/// <summary>Source-generated JSON for harness payloads.</summary>
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(JsonElement))]
public sealed partial class HarnessJson : JsonSerializerContext
{
    /// <summary>Relaxed escaping keeps Vietnamese readable in events and traces.</summary>
    public static HarnessJson Text { get; } = new(new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
}
