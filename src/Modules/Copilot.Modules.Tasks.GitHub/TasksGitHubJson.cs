using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Copilot.Modules.Tasks.GitHub.Linking;

namespace Copilot.Modules.Tasks.GitHub;

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(JsonElement?))]
[JsonSerializable(typeof(PrTimelineRef))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public sealed partial class TasksGitHubJson : JsonSerializerContext
{
    public static JsonSerializerOptions Tools { get; } = new TasksGitHubJson(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    }).Options;

    public static string Of(PrTimelineRef value) => JsonSerializer.Serialize(value, Default.PrTimelineRef);
}
