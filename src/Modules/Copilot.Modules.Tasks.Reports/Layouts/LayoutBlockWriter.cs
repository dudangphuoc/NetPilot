using System.Text;
using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class LayoutBlockWriter
{
    public static void Write(StringBuilder sb, LayoutBlock b, LayoutDataSet data, string summary, LayoutLabels labels, List<string> warnings)
    {
        sb.Append("<section data-block-id=\"").Append(HtmlText.Escape(b.Id)).Append("\" class=\"block block-").Append(b.Type);
        if (b.Tone is { } tone) sb.Append(" tone-").Append(tone);
        sb.Append("\">").Append(Inner(b, data, summary, labels, warnings)).Append("</section>");
    }

    private static string Inner(LayoutBlock b, LayoutDataSet data, string summary, LayoutLabels l, List<string> w) => b.Type switch
    {
        "heading" => Heading(b, data, w),
        "kicker" => $"<p class=\"kicker\">{LayoutText.Fill(b.Text, data, w)}</p>",
        "paragraph" => b.Binding is { } bind ? $"<p>{Joined(data.Rows(bind, w), l)}</p>" : $"<p>{LayoutText.Fill(b.Text, data, w)}</p>",
        "callout" or "banner" => $"<div class=\"{b.Type}\"><p>{LayoutText.Fill(b.Text, data, w)}</p></div>",
        "stat_line" => $"<p class=\"stat\">{LayoutText.Fill(b.Text ?? l.DefaultStat, data, w)}</p>",
        "bullet_list" => Bullets(b, data, l, w),
        "table" => LayoutTable.Write(b, data, l, w),
        "image" => b.Text is { } src && src.StartsWith("data:image/", StringComparison.Ordinal) && !src.Contains('"')
            ? $"<img src=\"{HtmlText.Escape(src)}\" alt=\"\">" : $"<p class=\"empty\">{l.Image}</p>",
        "attachment" => $"<p class=\"attachment\">{l.Attachment}: {LayoutText.Fill(b.Text, data, w)}</p>",
        "summary" => $"<p class=\"summary\">{HtmlText.Escape(summary)}</p>",
        "page_break" => "<div class=\"page-break\"></div>",
        _ => "",
    };

    private static string Heading(LayoutBlock b, LayoutDataSet data, List<string> w)
    {
        var level = b.Level ?? 2;
        var css = b.Numbered == true ? " class=\"num\"" : "";
        return $"<h{level}{css}>{LayoutText.Fill(b.Text, data, w)}</h{level}>";
    }

    private static string Joined(List<Dictionary<string, string>> rows, LayoutLabels l) =>
        rows.Count == 0 ? l.None + "." : string.Join("; ", rows.Select(LayoutText.Line));

    private static string Bullets(LayoutBlock b, LayoutDataSet data, LayoutLabels l, List<string> w)
    {
        List<string> lines = b.Binding is { } bind
            ? [.. data.Rows(bind, w).Select(Item)]
            : [.. (b.Text ?? "").Split('\n').Where(l => l.Trim().Length > 0).Select(l => $"<li>{LayoutText.Fill(l.Trim(), data, w)}</li>")];
        if (lines.Count == 0) return $"<ul><li class=\"empty\">{l.None}</li></ul>";
        return "<ul>" + string.Concat(lines) + "</ul>";
    }

    private static string Item(Dictionary<string, string> row)
    {
        return $"<li{LayoutItem.Attributes(row)}>{LayoutText.Line(row)}</li>";
    }
}
