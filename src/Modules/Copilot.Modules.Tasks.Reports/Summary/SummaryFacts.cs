using System.Text;
using Copilot.Modules.Tasks.Reports.Layouts;

namespace Copilot.Modules.Tasks.Reports.Summary;

public static class SummaryFacts
{
    private const int MaxRows = 40;

    public static string Build(LayoutDataSet data, string fallback)
    {
        var sb = new StringBuilder();
        sb.Append("project: ").Append(data.Project?.Name ?? "all my projects").Append('\n');
        sb.Append("period: ").Append(LayoutPeriod.Day(data.Period.Start)).Append(" to ").Append(LayoutPeriod.Day(data.Period.End)).Append('\n');
        sb.Append("counts: ").AppendJoin(", ", data.Counts().Select(c => $"{c.Key} {c.Value}")).Append('\n');
        foreach (var source in new[] { "delivered", "decisions", "commitments", "next_commitments", "changes" })
        {
            var rows = data.Rows(new LayoutBinding(source, Limit: MaxRows), []);
            sb.Append(source).Append(" (").Append(rows.Count).Append("):\n");
            foreach (var r in rows) sb.Append("- ").Append(Line(r)).Append('\n');
        }
        return sb.Append("baseline: ").Append(fallback).ToString();
    }

    private static string Line(Dictionary<string, string> r)
    {
        var head = $"{r.GetValueOrDefault("key")} {r.GetValueOrDefault("title")}".Trim();
        var detail = r.GetValueOrDefault("detail") is { Length: > 0 } d ? d : r.GetValueOrDefault("change") ?? "";
        return detail.Length > 0 ? $"{head} — {detail}" : head;
    }
}
