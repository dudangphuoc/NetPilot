using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Tasks.Live;

[JsonSerializable(typeof(TaskEvent))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class TaskEventJson : JsonSerializerContext
{
    public static string Write(TaskEvent e) => JsonSerializer.Serialize(e, Default.TaskEvent);

    public static TaskEvent? Read(string json) => JsonSerializer.Deserialize(json, Default.TaskEvent);
}
