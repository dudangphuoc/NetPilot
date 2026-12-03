using System.Globalization;
using System.Net;
using System.Text;

namespace Copilot.Modules.Tasks.Quality.Portfolio;

public static class PortfolioPerformanceHtml
{
    public const string Title = "Performance";

    public const string Css = """
        @page { size: A4 portrait; margin: 16mm; }
        body { font-family: "DejaVu Sans", sans-serif; font-size: 10pt; }
        h1 { font-size: 15pt; margin: 0 0 4pt; color: #312e81; }
        h2 { font-size: 12pt; margin: 12pt 0 4pt; color: #312e81; }
        p.range { color: #555; margin: 0 0 10pt; }
        table { border-collapse: collapse; width: 100%; }
        th, td { border: 0.5pt solid #999; padding: 3pt 5pt; text-align: right; }
        th { background: #eee; }
        td.text, th.text { text-align: left; }
        """;

    public static string Render(PortfolioPerformance data)
    {
        var html = new StringBuilder();
        html.Append("<h1>").Append(Title).Append("</h1><p class=\"range\">Period ").Append(PortfolioPerformanceReader.Date(data.From)).Append(" to ")
            .Append(PortfolioPerformanceReader.Date(data.To.AddDays(-1))).Append("</p><h2>1. Metrics</h2>");
        if (data.Rows.Count == 0) html.Append("<p>No data</p>");
        else
        {
            html.Append("<table><thead><tr><th class=\"text\">Group</th><th class=\"text\">Period</th><th>Throughput</th><th>Median cycle time (h)</th>")
                .Append("<th>On time</th><th>QA rework</th></tr></thead><tbody>");
            foreach (var r in data.Rows)
                html.Append("<tr><td class=\"text\">").Append(Text(r.GroupName)).Append("</td><td class=\"text\">").Append(Text(r.PeriodKey)).Append("</td><td>")
                    .Append(r.Throughput).Append("</td><td>").Append(Num(r.CycleTimeMedianHours)).Append("</td><td>")
                    .Append(r.OnTimeSample == 0 ? "–" : Num(r.OnTimeRate * 100) + "% (n=" + r.OnTimeSample + ")").Append("</td><td>").Append(r.QaRework)
                    .Append("</td></tr>");
            html.Append("</tbody></table>");
        }
        html.Append("<h2>2. Blockers</h2>");
        if (data.Blockers.Count == 0) return html.Append("<p>No open item is At risk or Late</p>").ToString();
        html.Append("<table><thead><tr><th class=\"text\">Group</th><th>Open blocked</th><th>Median age (days)</th></tr></thead><tbody>");
        foreach (var b in data.Blockers)
            html.Append("<tr><td class=\"text\">").Append(Text(b.GroupName)).Append("</td><td>").Append(b.OpenBlocked).Append("</td><td>")
                .Append(Num(b.MedianAgeDays)).Append("</td></tr>");
        return html.Append("</tbody></table>").ToString();
    }

    private static string Num(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    private static string Text(string value) => WebUtility.HtmlEncode(value);
}
