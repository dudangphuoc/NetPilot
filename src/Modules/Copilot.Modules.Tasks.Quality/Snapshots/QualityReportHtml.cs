using System.Globalization;
using System.Net;
using System.Text;
using Copilot.Modules.Tasks.Quality.Metrics;
using Copilot.Modules.Tasks.Quality.Persistence;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

public static class QualityReportHtml
{
    public const string Css = """
        body { font-family: "DejaVu Sans", sans-serif; font-size: 10pt; }
        h1 { font-size: 15pt; margin: 0 0 4pt; }
        p.range { color: #555; margin: 0 0 10pt; }
        table { border-collapse: collapse; width: 100%; }
        th, td { border: 0.5pt solid #999; padding: 3pt 5pt; text-align: right; }
        th { background: #eee; }
        td.person, td.month, th.person, th.month { text-align: left; }
        small { color: #777; }
        """;

    public static readonly string[] Metrics =
    [
        QualityMetrics.DoneCount, QualityMetrics.CycleTimeMedianHours, QualityMetrics.OnTimeRate, QualityMetrics.ReopenRate,
        QualityMetrics.ChangesRequestedRoundsAvg,
    ];

    public static readonly IReadOnlyDictionary<string, string> DefaultLabels = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["title"] = "Task quality", ["person"] = "Person", ["month"] = "Month", ["empty"] = "No data",
        ["truncated"] = "Only the newest values are shown; pick fewer months or one person to see the rest.",
        [QualityMetrics.DoneCount] = "Tasks done", [QualityMetrics.CycleTimeMedianHours] = "Median cycle time (h)",
        [QualityMetrics.OnTimeRate] = "On time", [QualityMetrics.ReopenRate] = "Reopened",
        [QualityMetrics.ChangesRequestedRoundsAvg] = "Changes requested (avg rounds)",
    };

    public static string Render(IReadOnlyList<SnapshotRow> rows, IReadOnlyDictionary<Guid, string> names, Func<string, string> label, DateOnly from, DateOnly to,
        bool truncated = false)
    {
        var html = new StringBuilder();
        html.Append("<h1>").Append(Text(label("title"))).Append("</h1><p class=\"range\">")
            .Append(Month(from)).Append(" – ").Append(Month(to)).Append("</p>");
        if (rows.Count == 0) return html.Append("<p>").Append(Text(label("empty"))).Append("</p>").ToString();
        html.Append("<table><thead><tr><th class=\"person\">").Append(Text(label("person"))).Append("</th><th class=\"month\">")
            .Append(Text(label("month"))).Append("</th>");
        foreach (var metric in Metrics) html.Append("<th>").Append(Text(label(metric))).Append("</th>");
        html.Append("</tr></thead><tbody>");
        var groups = rows.GroupBy(r => (r.PersonId, r.Month))
            .OrderBy(g => Name(names, g.Key.PersonId), StringComparer.OrdinalIgnoreCase).ThenBy(g => g.Key.PersonId).ThenByDescending(g => g.Key.Month);
        foreach (var g in groups) AppendRow(html, Name(names, g.Key.PersonId), g.Key.Month, g.ToDictionary(r => r.Metric, StringComparer.Ordinal));
        html.Append("</tbody></table>");
        if (truncated) html.Append("<p class=\"range\">").Append(Text(label("truncated"))).Append("</p>");
        return html.ToString();
    }

    private static void AppendRow(StringBuilder html, string person, DateOnly month, Dictionary<string, SnapshotRow> values)
    {
        html.Append("<tr><td class=\"person\">").Append(Text(person)).Append("</td><td class=\"month\">").Append(Month(month)).Append("</td>");
        foreach (var metric in Metrics)
        {
            html.Append("<td>");
            if (values.TryGetValue(metric, out var v))
                html.Append(Text(Format(metric, v.Value))).Append(" <small>n=").Append(v.Sample.ToString(CultureInfo.InvariantCulture)).Append("</small>");
            else html.Append('–');
            html.Append("</td>");
        }
        html.Append("</tr>");
    }

    public static string Format(string metric, decimal value) => metric switch
    {
        QualityMetrics.OnTimeRate or QualityMetrics.ReopenRate => (value * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%",
        QualityMetrics.DoneCount => value.ToString("0", CultureInfo.InvariantCulture),
        _ => value.ToString("0.##", CultureInfo.InvariantCulture),
    };

    private static string Name(IReadOnlyDictionary<Guid, string> names, Guid person) => names.TryGetValue(person, out var n) ? n : person.ToString()[..8];

    private static string Month(DateOnly month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    private static string Text(string value) => WebUtility.HtmlEncode(value);
}
