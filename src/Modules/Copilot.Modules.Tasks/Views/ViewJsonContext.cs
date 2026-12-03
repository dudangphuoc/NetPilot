using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Tasks.Views;

[JsonSerializable(typeof(ViewConfig))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public sealed partial class ViewJsonContext : JsonSerializerContext
{
    public static string Write(ViewConfig config) => JsonSerializer.Serialize(config, Default.ViewConfig);

    public static ViewConfig Read(string json) => JsonSerializer.Deserialize(json, Default.ViewConfig) ?? new ViewConfig();
}
