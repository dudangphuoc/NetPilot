namespace Copilot.Modules.Knowledge.Context;

public sealed record ContextFrontMatter(IReadOnlyDictionary<string, string> Fields, string Body)
{
    public static ContextFrontMatter Parse(string content)
    {
        var lines = (content.Length > 0 && content[0] == '\uFEFF' ? content[1..] : content).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var empty = new Dictionary<string, string>();
        if (lines.Length == 0 || lines[0].Trim() != "---") return new(empty, string.Join('\n', lines));
        var end = Array.FindIndex(lines, 1, l => l.Trim() == "---");
        if (end < 0) return new(empty, string.Join('\n', lines));
        return new(ReadFields(lines[1..end]), string.Join('\n', lines[(end + 1)..]));
    }

    private static Dictionary<string, string> ReadFields(string[] lines)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.Length == 0 || char.IsWhiteSpace(line[0])) continue;
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var key = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();
            if (value.Length > 0 && value[0] is '>' or '|')
            {
                var folded = new List<string>();
                while (i + 1 < lines.Length && (lines[i + 1].Length == 0 || char.IsWhiteSpace(lines[i + 1][0])))
                    if (lines[++i].Trim() is { Length: > 0 } part) folded.Add(part);
                value = string.Join(' ', folded);
            }
            fields.TryAdd(key, Unquote(value));
        }
        return fields;
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0] ? value[1..^1] : value;
}
