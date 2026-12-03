using System.Globalization;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutPeriod(DateOnly Start, DateOnly End)
{
    public static LayoutPeriod Resolve(DateOnly? end, int days, DateTimeOffset now)
    {
        var length = days == 0 ? 7 : days is 7 or 14 ? days : throw LayoutRules.Invalid("period_days", "7 or 14");
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var last = end ?? today.AddDays(-(int)today.DayOfWeek);
        return new LayoutPeriod(last.AddDays(1 - length), last);
    }

    public static DateOnly? Parse(string value) =>
        string.IsNullOrWhiteSpace(value) ? null
        : DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d
        : throw LayoutRules.Invalid("period_end", "A date like 2026-12-06");

    public static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
