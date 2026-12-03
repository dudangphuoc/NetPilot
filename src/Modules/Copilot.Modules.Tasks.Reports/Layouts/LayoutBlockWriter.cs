using System.Text;
using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class LayoutBlockWriter
{
    private const string DefaultStat =
        "On track {{counts.on_track}} · At risk {{counts.at_risk}} · Late {{counts.late}} · Needs update {{counts.needs_update}} · Decisions {{counts.decisions}}";

    public static void Write(StringBuilder sb, LayoutBlock b, LayoutDataSet data, string summary, List<string> warnings)
    {
        sb.Append("<section data-block-id=\"").Append(HtmlText.Escape(b.Id)).Append("\" class=\"block block-").Append(b.Type);
        if (b.Tone is { } tone) sb.Append(" tone-").Append(tone);
        sb.Append("\">").Append(Inner(b, data, summary, warnings)).Append("</section>");
    }

    private static string Inner(LayoutBlock b, LayoutDataSet data, string summary, List<string> w) => b.Type switch
    {
        "heading" => Heading(b, data, w),
        "kicker" => $"<p class=\"kicker\">{LayoutText.Fill(b.Text, data, w)}</p>",
        "paragraph" => b.Binding is { } bind ? $"<p>{Joined(data.Rows(bind, w))}</p>" : $"<p>{LayoutText.Fill(b.Text, data, w)}</p>",
        "callout" or "banner" => $"<div class=\"{b.Type}\"><p>{LayoutText.Fill(b.Text, data, w)}</p></div>",
        "stat_line" => $"<p class=\"stat\">{LayoutText.Fill(b.Text ?? DefaultStat, data, w)}</p>",
        "bullet_list" => Bullets(b, data, w),
        "table" => LayoutTable.Write(b, data, w),
        "image" => b.Text is { } src && src.StartsWith("data:image/", StringComparison.Ordinal) && !src.Contains('"')
            ? $"<img src=\"{HtmlText.Escape(src)}\" alt=\"\">" : "<p class=\"empty\">Image</p>",
        "attachment" => $"<p class=\"attachment\">Attachment: {LayoutText.Fill(b.Text, data, w)}</p>",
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

    private static string Joined(List<Dictionary<string, string>> rows) =>
        rows.Count == 0 ? "None." : string.Join("; ", rows.Select(LayoutText.Line));

    private static string Bullets(LayoutBlock b, LayoutDataSet data, List<string> w)
    {
        List<string> lines = b.Binding is { } bind
            ? [.. data.Rows(bind, w).Select(Item)]
            : [.. (b.Text ?? "").Split('\n').Where(l => l.Trim().Length > 0).Select(l => $"<li>{LayoutText.Fill(l.Trim(), data, w)}</li>")];
        if (lines.Count == 0) return "<ul><li class=\"empty\">None</li></ul>";
        return "<ul>" + string.Concat(lines) + "</ul>";
    }

    private static string Item(Dictionary<string, string> row)
    {
        var id = row.GetValueOrDefault(LayoutItem.ItemIdKey);
        return id is { Length: > 0 } ? $"<li data-item-id=\"{HtmlText.Escape(id)}\">{LayoutText.Line(row)}</li>" : $"<li>{LayoutText.Line(row)}</li>";
    }
}
