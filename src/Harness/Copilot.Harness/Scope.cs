using System.Text.Json.Nodes;

namespace Copilot.Harness;

/// <summary>Template lookup scope: "this", "@index", "../x" (parent), dotted paths into the JSON data.</summary>
public sealed class Scope(JsonNode? data, Scope? parent, int index)
{
    public JsonNode? Lookup(string path)
    {
        if (path.StartsWith("../", StringComparison.Ordinal)) return (parent ?? this).Lookup(path[3..]);
        if (path == "@index") return index < 0 ? null : JsonValue.Create(index);
        if (path is "this" or ".") return data;
        var node = data;
        foreach (var part in (path.StartsWith("this.", StringComparison.Ordinal) ? path[5..] : path).Split('.'))
            node = node is JsonObject o && o.TryGetPropertyValue(part, out var next) ? next : null;
        return node is null && parent is not null && !path.Contains('.') ? parent.Lookup(path) : node;
    }
}
