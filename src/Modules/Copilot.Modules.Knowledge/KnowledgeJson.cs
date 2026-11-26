using System.Text.Json.Serialization;

namespace Copilot.Modules.Knowledge;

/// <summary>Source-generated JSON for knowledge plugin arguments and results.</summary>
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(System.Text.Json.JsonElement))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public sealed partial class KnowledgeJson : JsonSerializerContext;
