using System.Net;
using System.Text.RegularExpressions;

namespace Copilot.Modules.Knowledge.Connectors.Web;

public static partial class HtmlText
{
    private const RegexOptions Html = RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    private const RegexOptions Text = RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;

    public static string ToPlain(string html)
    {
        var text = Hidden().Replace(html, " ");
        var open = Unclosed().Match(text);
        if (open.Success)
            text = text[..open.Index];
        text = Block().Replace(text, "\n");
        text = Cell().Replace(text, " ");
        text = Tag().Replace(text, "");
        text = WebUtility.HtmlDecode(text);
        text = LineBreak().Replace(text, "\n");
        text = Spaces().Replace(text, " ");
        text = LineEdge().Replace(text, "\n");
        text = BlankLines().Replace(text, "\n\n");
        return text.Trim();
    }

    [GeneratedRegex(@"<!--.*?-->|<(?:script|style|noscript|template)\b[^>]*>.*?</(?:script|style|noscript|template)\s*>", Html)]
    private static partial Regex Hidden();

    [GeneratedRegex(@"<!--|<(?:script|style|noscript|template)\b", Html)]
    private static partial Regex Unclosed();

    [GeneratedRegex(@"</?(?:p|div|br|li|ul|ol|h[1-6]|tr|table|thead|tbody|tfoot|section|article|header|footer|nav|blockquote|pre|hr|dd|dt|dl|main|aside|figure|figcaption|form|title|address|details|summary|caption)\b[^>]*>", Html)]
    private static partial Regex Block();

    [GeneratedRegex(@"</?(?:td|th)\b[^>]*>", Html)]
    private static partial Regex Cell();

    [GeneratedRegex(@"<[A-Za-z/!?][^>]*>", Html)]
    private static partial Regex Tag();

    [GeneratedRegex(@"\r\n?", Text)]
    private static partial Regex LineBreak();

    [GeneratedRegex(@"[^\S\n]+", Text)]
    private static partial Regex Spaces();

    [GeneratedRegex(@" ?\n ?", Text)]
    private static partial Regex LineEdge();

    [GeneratedRegex(@"\n{3,}", Text)]
    private static partial Regex BlankLines();
}
