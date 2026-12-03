using System.Globalization;
using System.Text;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Insights;

public static class BurnupSvg
{
    private const int Pad = 32;

    public static string Render(IReadOnlyList<InsightBurnupRow> rows, int width = 640, int height = 240)
    {
        var svg = new StringBuilder();
        svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\">");
        svg.Append(CultureInfo.InvariantCulture, $"<rect width=\"{width}\" height=\"{height}\" fill=\"#ffffff\"/>");
        svg.Append(CultureInfo.InvariantCulture,
            $"<line x1=\"{Pad}\" y1=\"{height - Pad}\" x2=\"{width - Pad}\" y2=\"{height - Pad}\" stroke=\"#d0d7de\"/>");
        if (rows.Count > 0)
        {
            var top = Math.Max(1, rows.Max(r => r.Scope));
            svg.Append(Line(rows, r => r.Scope, top, width, height, "#8c959f"));
            svg.Append(Line(rows, r => r.Done, top, width, height, "#1a7f37"));
            svg.Append(Label(Pad, height - 8, rows[0].Day));
            svg.Append(Label(width - Pad, height - 8, rows[^1].Day, "end"));
            svg.Append(CultureInfo.InvariantCulture, $"<text x=\"4\" y=\"{Pad}\" font-size=\"11\" fill=\"#57606a\">{top}</text>");
        }
        return svg.Append("</svg>").ToString();
    }

    private static string Line(IReadOnlyList<InsightBurnupRow> rows, Func<InsightBurnupRow, int> value, int top, int width, int height, string color)
    {
        var stepX = rows.Count > 1 ? (width - 2.0 * Pad) / (rows.Count - 1) : 0;
        var points = rows.Select((r, i) => string.Create(CultureInfo.InvariantCulture,
            $"{Pad + i * stepX:0.##},{height - Pad - value(r) * (height - 2.0 * Pad) / top:0.##}"));
        return $"<polyline fill=\"none\" stroke=\"{color}\" stroke-width=\"2\" points=\"{string.Join(' ', points)}\"/>";
    }

    private static string Label(int x, int y, DateOnly day, string anchor = "start") =>
        string.Create(CultureInfo.InvariantCulture,
            $"<text x=\"{x}\" y=\"{y}\" font-size=\"11\" fill=\"#57606a\" text-anchor=\"{anchor}\">{day:yyyy-MM-dd}</text>");
}
