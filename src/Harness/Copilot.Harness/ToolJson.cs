using System.Text.Json;
using System.Text.Json.Nodes;

namespace Copilot.Harness;

/// <summary>JSON helpers for tool arguments and results (relaxed escaping, no reflection).</summary>
public static class ToolJson
{
    public static string Serialize(IDictionary<string, object?>? args) => args is null
        ? "{}"
        : "{" + string.Join(",", args.Select(kv => $"{JsonSerializer.Serialize(kv.Key, HarnessJson.Text.String)}:{Value(kv.Value)}")) + "}";

    public static string Value(object? value) => value switch
    {
        null => "null",
        JsonElement e => JsonSerializer.Serialize(e, HarnessJson.Text.JsonElement),
        JsonNode n => n.ToJsonString(HarnessJson.Text.Options),
        string s => JsonSerializer.Serialize(s, HarnessJson.Text.String),
        bool b => b ? "true" : "false",
        int or long or double or decimal or float => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!,
        _ => JsonSerializer.Serialize(value.ToString() ?? "", HarnessJson.Text.String),
    };

    public static string Error(string code, string message) =>
        $"{{\"error\":{{\"code\":{JsonSerializer.Serialize(code, HarnessJson.Text.String)},\"message\":{JsonSerializer.Serialize(message, HarnessJson.Text.String)}}}}}";

    public static JsonElement ParseValue(string json) => JsonDocument.Parse(json).RootElement.Clone();

    public static JsonElement ParseObject(string json) => string.IsNullOrWhiteSpace(json) ? ParseValue("""{"type":"object"}""") : ParseValue(json);

    public static Dictionary<string, object?> ParseArguments(string json) =>
        ParseValue(json).EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value.Clone());
}
