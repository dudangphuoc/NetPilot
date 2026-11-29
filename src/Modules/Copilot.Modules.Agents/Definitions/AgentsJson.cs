using System.Text.Json.Serialization;

namespace Copilot.Modules.Agents.Definitions;

[JsonSerializable(typeof(AgentSpec))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class AgentsJson : JsonSerializerContext;
