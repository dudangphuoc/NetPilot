using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Tasks.Reports.Layouts;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true)]
[JsonSerializable(typeof(LayoutBody))]
[JsonSerializable(typeof(Dictionary<string, string>))]
public sealed partial class LayoutJson : JsonSerializerContext;
