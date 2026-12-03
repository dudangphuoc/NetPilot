using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Tasks.Items;

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(Guid))]
[JsonSerializable(typeof(DateTimeOffset))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(decimal))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(TaskTimelineRef))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class TasksJson : JsonSerializerContext
{
    public static string? Of(string? v) => v is null ? null : JsonSerializer.Serialize(v, Default.String);

    public static string? Of(Guid? v) => v is { } g ? JsonSerializer.Serialize(g, Default.Guid) : null;

    public static string? Of(DateTimeOffset? v) => v is { } d ? JsonSerializer.Serialize(d, Default.DateTimeOffset) : null;

    public static string? Of(int? v) => v is { } i ? JsonSerializer.Serialize(i, Default.Int32) : null;

    public static string? Of(decimal? v) => v is { } m ? JsonSerializer.Serialize(m, Default.Decimal) : null;

    public static string Of(string[] v) => JsonSerializer.Serialize(v, Default.StringArray);

    public static string Of(TaskTimelineRef v) => JsonSerializer.Serialize(v, Default.TaskTimelineRef);
}
