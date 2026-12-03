using System.Text.RegularExpressions;
using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static partial class LayoutText
{
    public const string UnknownPlaceholder = "LAYOUT_UNKNOWN_PLACEHOLDER";

    public static string Fill(string? text, LayoutDataSet data, List<string> warnings)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var filled = Placeholder().Replace(text, m => data.Placeholder(m.Groups[1].Value) ?? Unknown(warnings));
        return HtmlText.Escape(filled).Replace("\n", "<br>", StringComparison.Ordinal);
    }

    public static string Line(Dictionary<string, string> row)
    {
        var head = $"{row.GetValueOrDefault("key")} {row.GetValueOrDefault("title")}".Trim();
        return HtmlText.Escape(row.GetValueOrDefault("detail") is { Length: > 0 } detail ? $"{head} — {detail}" : head);
    }

    private static string Unknown(List<string> warnings)
    {
        if (!warnings.Contains(UnknownPlaceholder)) warnings.Add(UnknownPlaceholder);
        return "";
    }

    [GeneratedRegex(@"\{\{\s*([a-zA-Z_.]+)\s*\}\}")]
    private static partial Regex Placeholder();
}
