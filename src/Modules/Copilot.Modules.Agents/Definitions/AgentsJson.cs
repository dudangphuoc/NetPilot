using System.Text.Json.Serialization;

namespace Copilot.Modules.Agents.Definitions;

/// <summary>Source-generated JSON for the spec column.</summary>
[JsonSerializable(typeof(AgentSpec))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class AgentsJson : JsonSerializerContext;
