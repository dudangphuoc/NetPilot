using System.Text.Json;
using Copilot.Cqrs;

namespace Copilot.Modules.Knowledge.Connectors;

public static class ConnectorConfig
{
    public const string ExtensionsKey = "extensions";

    public static readonly IReadOnlyList<string> AllExtensions = [".md", ".txt", ".csv", ".json", ".html", ".pdf", ".docx", ".xlsx", ".pptx"];

    public static string Serialize(IReadOnlyDictionary<string, string> config) =>
        JsonSerializer.Serialize(new Dictionary<string, string>(config, StringComparer.Ordinal), KnowledgeJson.Default.DictionaryStringString);

    public static Dictionary<string, string> Parse(string json) =>
        JsonSerializer.Deserialize(json.Length == 0 ? "{}" : json, KnowledgeJson.Default.DictionaryStringString) ?? [];

    public static Dictionary<string, string> Normalize(IReadOnlyDictionary<string, string> config)
    {
        Dictionary<string, string> clean = [with(StringComparer.Ordinal)];
        foreach (var (key, value) in config)
            if (value.Trim().Length > 0) clean[key.Trim()] = value.Trim();
        return clean;
    }

    public static HashSet<string> Extensions(IReadOnlyDictionary<string, string> config)
    {
        if (!config.TryGetValue(ExtensionsKey, out var raw) || raw.Trim().Length == 0) return [with(StringComparer.OrdinalIgnoreCase), .. AllExtensions];
        HashSet<string> picked = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var extension = part.StartsWith('.') ? part.ToLowerInvariant() : "." + part.ToLowerInvariant();
            if (!AllExtensions.Contains(extension))
                throw new InvalidArgumentException("VALIDATION_FAILED", $"extensions: {part} is not one of {string.Join(',', AllExtensions)}");
            picked.Add(extension);
        }
        return picked.Count > 0 ? picked : throw new InvalidArgumentException("VALIDATION_FAILED", "extensions: pick at least one");
    }

    public static bool Same(IReadOnlyDictionary<string, string> a, IReadOnlyDictionary<string, string> b) =>
        a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var v) && v == p.Value);

    public static string Hint(string secret) => secret.Length >= 12 ? "…" + secret[^4..] : "";
}
