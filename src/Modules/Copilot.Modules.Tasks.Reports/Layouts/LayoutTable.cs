using System.Text;
using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class LayoutTable
{
    public static string Write(LayoutBlock b, LayoutDataSet data, List<string> warnings)
    {
        var columns = b.Columns is { Count: > 0 } given ? given : Defaults(b.Binding?.Source);
        var sb = new StringBuilder("<table><thead><tr>");
        foreach (var c in columns) sb.Append("<th>").Append(LayoutText.Fill(c.Header, data, warnings)).Append("</th>");
        sb.Append("</tr></thead><tbody>");
        var rows = Rows(b, columns, data, warnings);
        foreach (var (id, cells) in rows)
        {
            sb.Append(id is { Length: > 0 } ? $"<tr data-item-id=\"{HtmlText.Escape(id)}\">" : "<tr>");
            foreach (var cell in cells) sb.Append("<td>").Append(cell).Append("</td>");
            sb.Append("</tr>");
        }
        if (rows.Count == 0) sb.Append("<tr><td class=\"empty\" colspan=\"").Append(columns.Count).Append("\">None</td></tr>");
        return sb.Append("</tbody></table>").ToString();
    }

    private static List<(string? Id, List<string> Cells)> Rows(LayoutBlock b, List<LayoutColumn> columns, LayoutDataSet data, List<string> warnings)
    {
        if (b.Binding is not { } bind) return [.. (b.Rows ?? []).Select(r => ((string?)null, r.Select(cell => LayoutText.Fill(cell, data, warnings)).ToList()))];
        if (LayoutDataSet.ItemSources.Contains(bind.Source))
            foreach (var c in columns) data.RequireField(c.Field ?? c.Header, warnings);
        return [.. data.Rows(bind, warnings).Select(r => (r.GetValueOrDefault(LayoutItem.ItemIdKey),
            columns.Select(c => HtmlText.Escape(r.GetValueOrDefault((c.Field ?? c.Header).Trim()) ?? "")).ToList()))];
    }

    private static List<LayoutColumn> Defaults(string? source) => source switch
    {
        "health_counts" => [new("Health", "health"), new("Count", "count")],
        "insights" => [new("Status", "status"), new("Count", "count")],
        "changes" => [new("Key", "key"), new("Title", "title"), new("Change", "change")],
        "project" => [new("Key", "key"), new("Name", "name")],
        _ => [new("Key", "key"), new("Title", "title"), new("Status", "status")],
    };
}
