using System.Text;
using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class LayoutTable
{
    public static string Write(LayoutBlock b, LayoutDataSet data, LayoutLabels labels, List<string> warnings)
    {
        var columns = b.Columns is { Count: > 0 } given ? given : Defaults(b.Binding?.Source, labels);
        var sb = new StringBuilder("<table><thead><tr>");
        foreach (var c in columns) sb.Append("<th>").Append(LayoutText.Fill(c.Header, data, warnings)).Append("</th>");
        sb.Append("</tr></thead><tbody>");
        var rows = Rows(b, columns, data, warnings);
        foreach (var (attributes, cells) in rows)
        {
            sb.Append("<tr").Append(attributes).Append('>');
            foreach (var cell in cells) sb.Append("<td>").Append(cell).Append("</td>");
            sb.Append("</tr>");
        }
        if (rows.Count == 0) sb.Append("<tr><td class=\"empty\" colspan=\"").Append(columns.Count).Append("\">").Append(labels.None).Append("</td></tr>");
        return sb.Append("</tbody></table>").ToString();
    }

    private static List<(string Attributes, List<string> Cells)> Rows(LayoutBlock b, List<LayoutColumn> columns, LayoutDataSet data, List<string> warnings)
    {
        if (b.Binding is not { } bind) return [.. (b.Rows ?? []).Select(r => ("", r.Select(cell => LayoutText.Fill(cell, data, warnings)).ToList()))];
        if (LayoutDataSet.ItemSources.Contains(bind.Source))
            foreach (var c in columns) data.RequireField(c.Field ?? c.Header, warnings);
        return [.. data.Rows(bind, warnings).Select(r => (LayoutItem.Attributes(r),
            columns.Select(c => HtmlText.Escape(r.GetValueOrDefault((c.Field ?? c.Header).Trim()) ?? "")).ToList()))];
    }

    private static List<LayoutColumn> Defaults(string? source, LayoutLabels l) => source switch
    {
        "health_counts" => [new(l.Health, "health"), new(l.Count, "count")],
        "insights" => [new(l.Status, "status"), new(l.Count, "count")],
        "changes" => [new(l.Key, "key"), new(l.Title, "title"), new(l.Change, "change")],
        "project" => [new(l.Key, "key"), new(l.Name, "name")],
        _ => [new(l.Key, "key"), new(l.Title, "title"), new(l.Status, "status")],
    };
}
