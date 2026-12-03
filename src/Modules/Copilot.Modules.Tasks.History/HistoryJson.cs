using System.Text.Json;
using System.Text.Json.Serialization;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.History.Releases;

namespace Copilot.Modules.Tasks.History;

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(List<TaskPullRequest>))]
[JsonSerializable(typeof(List<ReleaseTaskRow>))]
[JsonSerializable(typeof(ReleaseTimelineRef))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class HistoryJson : JsonSerializerContext
{
    public static string Of(List<TaskPullRequest> v) => JsonSerializer.Serialize(v, Default.ListTaskPullRequest);

    public static string Of(List<ReleaseTaskRow> v) => JsonSerializer.Serialize(v, Default.ListReleaseTaskRow);

    public static string Of(ReleaseTimelineRef v) => JsonSerializer.Serialize(v, Default.ReleaseTimelineRef);

    public static List<TaskPullRequest> PullRequests(string json) => JsonSerializer.Deserialize(json, Default.ListTaskPullRequest) ?? [];

    public static List<ReleaseTaskRow> Tasks(string json) => JsonSerializer.Deserialize(json, Default.ListReleaseTaskRow) ?? [];
}
