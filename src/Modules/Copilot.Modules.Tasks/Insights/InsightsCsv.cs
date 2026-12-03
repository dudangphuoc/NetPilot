using System.Globalization;
using System.Text;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Insights;

public static class InsightsCsv
{
    public static byte[] Burnup(List<InsightBurnupRow> rows) =>
        Encode(["date", "scope", "done"], rows.Select(r => new[] { Day(r.Day), Num(r.Scope), Num(r.Done) }));

    public static byte[] Iterations(List<InsightIterationRow> rows) =>
        Encode(["iteration", "starts_on", "ends_on", "state", "total", "todo", "in_progress", "done"],
            rows.Select(r => new[] { r.Name, Day(r.StartsOn), Day(r.EndsOn), r.State, Num(r.Total), Num(r.Todo), Num(r.InProgress), Num(r.Done) }));

    public static byte[] Breakdown(List<InsightBreakdownRow> rows) =>
        Encode(["group", "total", "todo", "in_progress", "done"],
            rows.Select(r => new[] { r.Label, Num(r.Total), Num(r.Todo), Num(r.InProgress), Num(r.Done) }));

    private static byte[] Encode(string[] header, IEnumerable<string[]> rows)
    {
        var text = new StringBuilder();
        text.Append(string.Join(',', header.Select(Cell))).Append("\r\n");
        foreach (var row in rows) text.Append(string.Join(',', row.Select(Cell))).Append("\r\n");
        var body = Encoding.UTF8.GetBytes(text.ToString());
        return [.. Encoding.UTF8.Preamble, .. body];
    }

    private static string Cell(string value)
    {
        var safe = value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;
        return safe.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? "\"" + safe.Replace("\"", "\"\"") + "\"" : safe;
    }

    private static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);
}
