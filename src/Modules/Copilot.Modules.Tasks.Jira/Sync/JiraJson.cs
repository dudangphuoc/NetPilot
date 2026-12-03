using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Tasks.Jira.Sync;

[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(Dictionary<string, string?>))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class JiraJson : JsonSerializerContext
{
    public static string Of(string[] v) => JsonSerializer.Serialize(v, Default.StringArray);

    public static string[] Strings(string? json) => string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize(json, Default.StringArray) ?? [];

    public static string Of(IReadOnlyDictionary<string, string?> v) =>
        JsonSerializer.Serialize(v.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal), Default.DictionaryStringString);

    public static Dictionary<string, string?> Snapshot(string? json) =>
        string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize(json, Default.DictionaryStringString) ?? [];
}
