using System.Text.Json.Serialization;

namespace Copilot.Modules.Agents.Environments;

[JsonSerializable(typeof(EnvironmentSettings))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public sealed partial class EnvironmentsJson : JsonSerializerContext;
