namespace Copilot.Harness;

public sealed partial class TemplateRenderer
{
    private static List<TemplateNode> Parse(string template)
    {
        var pos = 0;
        var root = ParseBlock(template, ref pos, null);
        if (pos < template.Length) throw new FormatException($"Unexpected closing tag at {pos}");
        return root.Children;
    }

    private static TemplateNode ParseBlock(string t, ref int pos, string? closing)
    {
        var block = new TemplateNode(TemplateNodeKind.Text, "");
        var target = block.Children;
        while (pos < t.Length)
        {
            var open = t.IndexOf("{{", pos, StringComparison.Ordinal);
            if (open < 0) { target.Add(Text(t[pos..])); pos = t.Length; break; }
            if (open > pos) target.Add(Text(t[pos..open]));
            var triple = t.AsSpan(open).StartsWith("{{{");
            var end = t.IndexOf(triple ? "}}}" : "}}", open, StringComparison.Ordinal);
            if (end < 0) throw new FormatException($"Unclosed tag at {open}");
            var tag = t[(open + (triple ? 3 : 2))..end].Trim();
            pos = end + (triple ? 3 : 2);
            if (tag.StartsWith('/')) return Close(block, tag[1..].Trim(), closing, open);
            if (tag == "else" && closing is not null) { target = block.Else; continue; }
            if (Tag(t, ref pos, tag) is { } node) target.Add(node);
        }
        if (closing is not null) throw new FormatException($"Missing {{{{/{closing}}}}}");
        return block;
    }

    private static TemplateNode? Tag(string t, ref int pos, string tag)
    {
        if (tag.StartsWith('!')) return null;
        if (tag.StartsWith('>')) return new TemplateNode(TemplateNodeKind.Partial, tag[1..].Trim());
        if (!tag.StartsWith('#')) return new TemplateNode(TemplateNodeKind.Value, tag);
        var space = tag.IndexOf(' ');
        var helper = space < 0 ? tag[1..] : tag[1..space];
        var kind = helper switch { "if" => TemplateNodeKind.If, "each" => TemplateNodeKind.Each, _ => throw new FormatException($"Unknown helper '{helper}'") };
        var inner = ParseBlock(t, ref pos, helper);
        return new TemplateNode(kind, space < 0 ? "" : tag[(space + 1)..].Trim()) { Children = inner.Children, Else = inner.Else };
    }

    private static TemplateNode Close(TemplateNode block, string name, string? closing, int at) =>
        name == closing ? block : throw new FormatException($"Unexpected {{{{/{name}}}}} at {at}");

    private static TemplateNode Text(string value) => new(TemplateNodeKind.Text, value);
}
