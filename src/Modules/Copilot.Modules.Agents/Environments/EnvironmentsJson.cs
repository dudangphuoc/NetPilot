using System.Text.Json.Serialization;

namespace Copilot.Modules.Agents.Environments;

/// <summary>Source-generated JSON for agents.environments.settings.</summary>
[JsonSerializable(typeof(EnvironmentSettings))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public sealed partial class EnvironmentsJson : JsonSerializerContext;
