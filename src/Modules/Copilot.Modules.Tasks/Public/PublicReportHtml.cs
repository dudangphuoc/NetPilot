using System.Net;
using System.Text;
using System.Text.Json;

namespace Copilot.Modules.Tasks.Public;

public static class PublicReportHtml
{
    public const string Css = "body{font-family:sans-serif;font-size:11pt}table{border-collapse:collapse;width:100%}th,td{border:1px solid #ccc;padding:4px;text-align:left}";

    public static string Title(PublicReportRow r) => $"{r.ProjectName} {r.PeriodStart:yyyy-MM-dd} - {r.PeriodEnd:yyyy-MM-dd}";

    public static string Render(PublicReportRow r)
    {
        var sb = new StringBuilder();
        sb.Append("<h1>").Append(Encode(Title(r))).Append("</h1><table><thead><tr><th>Title</th><th>Done</th><th>Health</th><th>Forecast</th></tr></thead><tbody>");
        using var doc = JsonDocument.Parse(r.Data);
        if (doc.RootElement.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Object)
            foreach (var item in items.EnumerateObject().Select(p => p.Value).Where(v => v.ValueKind == JsonValueKind.Object))
                sb.Append("<tr><td>").Append(Encode(Text(item, "title"))).Append("</td><td>").Append(Done(item) ? "yes" : "no")
                    .Append("</td><td>").Append(Encode(Text(item, "health"))).Append("</td><td>").Append(Encode(Text(item, "forecast"))).Append("</td></tr>");
        return sb.Append("</tbody></table>").ToString();
    }

    private static bool Done(JsonElement e) => e.TryGetProperty("done", out var v) && v.ValueKind == JsonValueKind.True;

    private static string Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static string Encode(string text) => WebUtility.HtmlEncode(text);
}
