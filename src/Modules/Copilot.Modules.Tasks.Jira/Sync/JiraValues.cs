using System.Globalization;
using Copilot.Modules.Tasks.Jira.Client;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraValues
{
    public const int MaxLabels = 50;
    public const int MaxLabelLength = 80;

    public static string Title(string? value, string fallback) => Cut(value?.Trim(), 500) is { Length: > 0 } t ? t : fallback;

    public static string Description(string? markdown) => Cut(JiraAdf.Normalize(markdown ?? ""), 100_000) ?? "";

    public static string Status(string? value) => Cut(value?.Trim(), 60) is { Length: > 0 } s ? s : "To Do";

    public static string BoardStatus(string category) => category switch
    {
        "done" => "Done",
        "in_progress" => "In Progress",
        _ => "To Do",
    };

    public static string? Priority(string? value) => Cut(value?.Trim(), 40) is { Length: > 0 } p ? p : null;

    public static string? Due(DateTimeOffset? value) => value?.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static DateTimeOffset? ParseDue(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? new DateTimeOffset(d.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
            : null;

    public static string? Estimate(long? seconds) => seconds is >= 0 and <= int.MaxValue ? seconds.Value.ToString(CultureInfo.InvariantCulture) : null;

    public static int? ParseEstimate(string? value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var s) ? s : null;

    public static string? Points(decimal? value) =>
        value is { } v && v >= 0 && v < 1_000_000m ? decimal.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture) : null;

    public static decimal? ParsePoints(string? value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var p) ? p : null;

    public static string Labels(IEnumerable<string> labels) =>
        JiraJson.Of([.. labels.Select(l => Cut(l.Trim(), MaxLabelLength) ?? "").Where(l => l.Length > 0).Distinct(StringComparer.Ordinal)
            .Take(MaxLabels).Order(StringComparer.Ordinal)]);

    public static string[] ParseLabels(string? json) => JiraJson.Strings(json);

    private static string? Cut(string? value, int max) => value is null ? null : value.Length <= max ? value : value[..max];
}
