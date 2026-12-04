using System.Text.Json.Serialization;
using Copilot.Modules.Tasks.Public;

namespace Copilot.Server.Http;

[JsonSerializable(typeof(PublicProject))]
[JsonSerializable(typeof(PublicLocation))]
[JsonSerializable(typeof(List<PublicDirectoryEntry>))]
[JsonSerializable(typeof(List<PublicView>))]
[JsonSerializable(typeof(List<PublicItem>))]
[JsonSerializable(typeof(PublicItemDetail))]
[JsonSerializable(typeof(PublicInsights))]
[JsonSerializable(typeof(List<PublicReport>))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class PublicJson : JsonSerializerContext;
