using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Copilot.Modules.Tasks.Jira.Client;

public static class JiraAdf
{
    private const string Fence = "```";

    public static string ToMarkdown(JsonElement doc, Func<string?, string?, string?>? media = null)
    {
        if (doc.ValueKind == JsonValueKind.String) return Normalize(doc.GetString() ?? "");
        if (doc.ValueKind != JsonValueKind.Object) return "";
        return Normalize(string.Join("\n\n", Children(doc).Select(b => Block(b, media)).Where(b => b.Length > 0)));
    }

    public static IEnumerable<(string? Id, string? Alt)> Media(JsonElement doc)
    {
        if (doc.ValueKind != JsonValueKind.Object) yield break;
        if (Type(doc) is "media" or "mediaInline") yield return (Attr(doc, "id"), Attr(doc, "alt"));
        foreach (var child in Children(doc))
            foreach (var m in Media(child))
                yield return m;
    }

    public static JsonObject FromMarkdown(string markdown)
    {
        var content = new JsonArray();
        var lines = Normalize(markdown).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Length == 0) continue;
            var start = i;
            if (lines[i].StartsWith(Fence, StringComparison.Ordinal))
            {
                while (++i < lines.Length && lines[i] != Fence) { }
                content.Add((JsonNode)CodeBlock(lines[start][Fence.Length..], lines[(start + 1)..Math.Min(i, lines.Length)]));
                continue;
            }
            while (i + 1 < lines.Length && lines[i + 1].Length > 0 && !lines[i + 1].StartsWith(Fence, StringComparison.Ordinal)) i++;
            content.Add((JsonNode)Paragraph(lines[start..(i + 1)]));
        }
        return new JsonObject { ["type"] = "doc", ["version"] = 1, ["content"] = content };
    }

    public static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim('\n', ' ');

    private static JsonObject Paragraph(string[] lines)
    {
        var inline = new JsonArray();
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) inline.Add((JsonNode)new JsonObject { ["type"] = "hardBreak" });
            if (lines[i].Length > 0) inline.Add((JsonNode)new JsonObject { ["type"] = "text", ["text"] = lines[i] });
        }
        return new JsonObject { ["type"] = "paragraph", ["content"] = inline };
    }

    private static JsonObject CodeBlock(string language, string[] lines)
    {
        var block = new JsonObject { ["type"] = "codeBlock", ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = string.Join('\n', lines) }) };
        if (language.Trim().Length > 0) block["attrs"] = new JsonObject { ["language"] = language.Trim() };
        return block;
    }

    private static string Block(JsonElement node, Func<string?, string?, string?>? media) => Type(node) switch
    {
        "paragraph" => Inline(node, media),
        "heading" => new string('#', Math.Clamp(Attr(node, "level") is { } l && int.TryParse(l, out var n) ? n : 1, 1, 6)) + " " + Inline(node, media),
        "bulletList" => string.Join('\n', Children(node).Select(item => "- " + Indent(ItemText(item, media)))),
        "orderedList" => string.Join('\n', Children(node).Select((item, i) => $"{i + 1}. " + Indent(ItemText(item, media)))),
        "codeBlock" => Fence + (Attr(node, "language") ?? "") + "\n" + Inline(node, null) + "\n" + Fence,
        "blockquote" => string.Join('\n', string.Join("\n\n", Children(node).Select(b => Block(b, media))).Split('\n').Select(l => "> " + l)),
        "rule" => "---",
        "mediaSingle" or "mediaGroup" => string.Join('\n', Children(node).Select(m => Image(m, media)).Where(i => i.Length > 0)),
        "media" => Image(node, media),
        _ => Children(node).Any() ? string.Join("\n\n", Children(node).Select(b => Block(b, media)).Where(b => b.Length > 0)) : Inline(node, media),
    };

    private static string Image(JsonElement node, Func<string?, string?, string?>? media)
    {
        if (media is null || Type(node) is not ("media" or "mediaInline")) return "";
        var alt = Attr(node, "alt");
        if (media(Attr(node, "id"), alt) is not { Length: > 0 } url) return "";
        return $"![{(alt ?? "").Replace('[', '(').Replace(']', ')')}]({url})";
    }

    private static string ItemText(JsonElement item, Func<string?, string?, string?>? media) =>
        string.Join('\n', Children(item).Select(b => Block(b, media)).Where(b => b.Length > 0));

    private static string Indent(string text) => text.Replace("\n", "\n  ", StringComparison.Ordinal);

    private static string Inline(JsonElement node, Func<string?, string?, string?>? media)
    {
        var sb = new StringBuilder();
        foreach (var child in Children(node)) sb.Append(InlineNode(child, media));
        return sb.ToString();
    }

    private static string InlineNode(JsonElement node, Func<string?, string?, string?>? media) => Type(node) switch
    {
        "text" => Marked(node, node.TryGetProperty("text", out var t) ? t.GetString() ?? "" : ""),
        "hardBreak" => "\n",
        "mention" or "emoji" or "status" => Attr(node, "text") ?? Attr(node, "shortName") ?? "",
        "inlineCard" => Attr(node, "url") ?? "",
        "date" => Attr(node, "timestamp") ?? "",
        "mediaInline" => Image(node, media),
        _ => Inline(node, media),
    };

    private static string Marked(JsonElement node, string text)
    {
        if (!node.TryGetProperty("marks", out var marks) || marks.ValueKind != JsonValueKind.Array) return text;
        foreach (var mark in marks.EnumerateArray())
            text = Type(mark) switch
            {
                "code" => "`" + text + "`",
                "strong" => "**" + text + "**",
                "em" => "*" + text + "*",
                "strike" => "~~" + text + "~~",
                "link" => $"[{text}]({Attr(mark, "href")})",
                _ => text,
            };
        return text;
    }

    private static IEnumerable<JsonElement> Children(JsonElement node) =>
        node.ValueKind == JsonValueKind.Object && node.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array
            ? content.EnumerateArray()
            : [];

    private static string Type(JsonElement node) =>
        node.ValueKind == JsonValueKind.Object && node.TryGetProperty("type", out var type) ? type.GetString() ?? "" : "";

    private static string? Attr(JsonElement node, string name) =>
        node.TryGetProperty("attrs", out var attrs) && attrs.ValueKind == JsonValueKind.Object && attrs.TryGetProperty(name, out var value)
            ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString()
            : null;
}
