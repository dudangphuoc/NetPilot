using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Meta tools of a dynamic expert (C-28): tool_search finds plugins and tools by keywords, tool_load adds them
/// to the run; plus keyword scoring for the preload.</summary>
public static class ExpertTools
{
    public const string Search = "tool_search";
    public const string Load = "tool_load";
    public const int MaxLoaded = 32;

    public static IEnumerable<AITool> Declarations() =>
    [
        AIFunctionFactory.CreateDeclaration(Search, "Find plugins and tools that can help with the task. Use short keywords (any language).",
            Schema("""{"type":"object","properties":{"query":{"type":"string","description":"keywords"}},"required":["query"]}""")),
        AIFunctionFactory.CreateDeclaration(Load, "Load plugins (by key) or tools (by name) found with tool_search; they are usable from the next step.",
            Schema("""{"type":"object","properties":{"names":{"type":"array","items":{"type":"string"}}},"required":["names"]}""")),
    ];

    public static bool IsMeta(string name) => name is Search or Load;

    /// <summary>Whether the text names one of the keywords as a whole word or phrase (C-51): "theo" no longer matches
    /// "theory", and a keyword inside another word does not count.</summary>
    public static bool Mentions(string text, IEnumerable<string> keywords)
    {
        var t = text.ToLowerInvariant();
        foreach (var k in keywords.Select(k => k.ToLowerInvariant()).Where(k => k.Length > 0))
            for (var i = t.IndexOf(k, StringComparison.Ordinal); i >= 0; i = t.IndexOf(k, i + 1, StringComparison.Ordinal))
                if ((i == 0 || !char.IsLetterOrDigit(t[i - 1])) && (i + k.Length == t.Length || !char.IsLetterOrDigit(t[i + k.Length]))) return true;
        return false;
    }

    public static int Score(string query, params string[] fields)
    {
        var text = string.Join(' ', fields).ToLowerInvariant();
        return Words(query).Count(w => text.Contains(w, StringComparison.Ordinal));
    }

    public static string SearchResult(string query, IReadOnlyList<ToolPlugin> plugins, IReadOnlyList<AIFunction> tools)
    {
        var p = plugins.Select(x => (x, s: Score(query, x.Key, x.Name, x.Description, string.Join(' ', x.Keywords))))
            .Where(x => x.s > 0).OrderByDescending(x => x.s).Take(5)
            .Select(x => new JsonObject { ["plugin"] = x.x.Key, ["name"] = x.x.Name, ["description"] = x.x.Description });
        var t = tools.Select(x => (x, s: Score(query, x.Name, x.Description))).Where(x => x.s > 0).OrderByDescending(x => x.s).Take(8)
            .Select(x => new JsonObject { ["tool"] = x.x.Name, ["description"] = x.x.Description });
        return new JsonObject { ["plugins"] = new JsonArray([.. p]), ["tools"] = new JsonArray([.. t]) }.ToJsonString();
    }

    public static string Names(IDictionary<string, object?>? args, string key) => args?.TryGetValue(key, out var v) == true ? v switch
    {
        JsonElement { ValueKind: JsonValueKind.Array } a => string.Join(',', a.EnumerateArray().Select(e => e.ToString())),
        JsonElement e => e.ToString(),
        null => "",
        _ => v.ToString() ?? "",
    } : "";

    private static IEnumerable<string> Words(string query) =>
        query.ToLowerInvariant().Split([' ', ',', '.', ';', ':', '/', '-', '_', '?', '!', '\n'], StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 2).Distinct();

    private static JsonElement Schema(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
