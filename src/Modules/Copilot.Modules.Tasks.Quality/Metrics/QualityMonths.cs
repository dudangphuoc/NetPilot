namespace Copilot.Modules.Tasks.Quality.Metrics;

public static class QualityMonths
{
    public const int RetainedMonths = 24;

    public static DateOnly Of(DateOnly day) => new(day.Year, day.Month, 1);

    public static DateOnly Of(DateTimeOffset at)
    {
        var utc = at.UtcDateTime;
        return new(utc.Year, utc.Month, 1);
    }

    public static (DateTimeOffset From, DateTimeOffset To) Range(DateOnly month)
    {
        var from = new DateTimeOffset(Of(month).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        return (from, from.AddMonths(1));
    }
}
