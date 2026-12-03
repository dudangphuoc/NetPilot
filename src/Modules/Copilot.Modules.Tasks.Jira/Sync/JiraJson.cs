using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Tasks.Jira.Sync;

[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(Dictionary<string, string?>))]
[JsonSerializable(typeof(Dictionary<string, JiraConflictValue>))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class JiraJson : JsonSerializerContext
{
    public static string Of(string[] v) => JsonSerializer.Serialize(v, Default.StringArray);

    public static string[] Strings(string? json) => string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize(json, Default.StringArray) ?? [];

    public static string Of(IReadOnlyDictionary<string, string?> v) =>
        JsonSerializer.Serialize(v.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal), Default.DictionaryStringString);

    public static Dictionary<string, string?> Snapshot(string? json) =>
        string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize(json, Default.DictionaryStringString) ?? [];

    public static string? Of(Dictionary<string, JiraConflictValue> v) => v.Count == 0 ? null : JsonSerializer.Serialize(v, Default.DictionaryStringJiraConflictValue);

    public static Dictionary<string, JiraConflictValue> Conflicts(string? json) =>
        string.IsNullOrEmpty(json) ? new(StringComparer.Ordinal)
            : new(JsonSerializer.Deserialize(json, Default.DictionaryStringJiraConflictValue) ?? [], StringComparer.Ordinal);
}
