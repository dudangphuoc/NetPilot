using System.Text;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Run;

public static class ContextBlocks
{
    public static string Line(string uri, string kind, string title, string summary) => $"- {uri} [{kind}] {Flat(title)} — {Flat(summary)}";

    public static string General(IReadOnlyList<ContextSection> sections, bool hint)
    {
        var text = new StringBuilder("## Working context\nIndex of shared, workspace and personal context (summaries only).");
        if (hint) text.Append(" Read an item with context_get {\"uri\": \"<uri>\"}; search with context_search.");
        foreach (var section in sections)
        {
            text.Append("\n### ").Append(section.Heading);
            foreach (var line in section.Lines) text.Append('\n').Append(line);
        }
        return text.ToString();
    }

    public static string McpIndex(string server, IReadOnlyList<string> lines) => Heading(server) + "\n" + string.Join('\n', lines);

    public static string McpFull(string server, IEnumerable<ContextRunMcpRow> items) =>
        Heading(server) + "\n" + string.Join("\n\n", items.Select(i => $"### {Flat(i.Title)} ({i.Uri})\n{i.Content.TrimEnd()}"));

    private static string Heading(string server) => $"## Context for MCP server \"{server}\"";

    private static string Flat(string text) =>
        string.Join(' ', string.Create(text.Length, text, (span, source) =>
        {
            for (var i = 0; i < source.Length; i++) span[i] = char.IsControl(source[i]) || source[i] is '\u2028' or '\u2029' ? ' ' : source[i];
        }).Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
