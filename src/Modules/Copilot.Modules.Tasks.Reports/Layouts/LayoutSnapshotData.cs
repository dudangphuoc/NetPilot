using System.Text.Json.Nodes;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class LayoutSnapshotData
{
    public static string Serialize(IEnumerable<LayoutItem> items)
    {
        var map = new JsonObject();
        foreach (var i in items)
            map[i.Id.ToString()] = new JsonObject
            {
                ["key"] = i.Key, ["title"] = i.Title, ["done"] = i.Done, ["health"] = i.Value("health"), ["forecast"] = i.Value("forecast"),
            };
        return new JsonObject { ["items"] = map }.ToJsonString();
    }

    public static List<LayoutChange> Compare(string? previous, IEnumerable<LayoutItem> items)
    {
        if (previous is null || JsonNode.Parse(previous)?["items"] is not JsonObject before) return [];
        var changes = new List<LayoutChange>();
        foreach (var i in items) changes.AddRange(Diff(i, before[i.Id.ToString()] as JsonObject));
        return changes;
    }

    private static IEnumerable<LayoutChange> Diff(LayoutItem i, JsonObject? old)
    {
        if (old is null)
        {
            yield return new LayoutChange(i.Key, i.Title, "New");
            yield break;
        }
        if (i.Done && !(old["done"] is JsonValue v && v.TryGetValue<bool>(out var done) && done)) yield return new LayoutChange(i.Key, i.Title, "Closed");
        var (health, forecast) = (Text(old, "health"), Text(old, "forecast"));
        if (health != i.Value("health")) yield return new LayoutChange(i.Key, i.Title, $"Health: {Or(health)} -> {Or(i.Value("health"))}");
        if (forecast != i.Value("forecast")) yield return new LayoutChange(i.Key, i.Title, $"Forecast: {Or(forecast)} -> {Or(i.Value("forecast"))}");
    }

    private static string Text(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    private static string Or(string value) => value.Length > 0 ? value : "none";
}
