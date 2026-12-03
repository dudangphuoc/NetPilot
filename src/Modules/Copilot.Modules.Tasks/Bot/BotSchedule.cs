using Copilot.Cqrs;
using Cronos;

namespace Copilot.Modules.Tasks.Bot;

public static class BotSchedule
{
    public const int MinIntervalMinutes = 15;
    private const int Checked = 10;

    public static DateTimeOffset? Next(string cron, string timezone, DateTimeOffset utc)
    {
        var (expression, zone) = Parse(cron, timezone);
        return expression.GetNextOccurrence(utc.UtcDateTime, zone) is { } next ? new DateTimeOffset(next, TimeSpan.Zero) : null;
    }

    public static void Validate(string cron, string timezone, DateTimeOffset from)
    {
        List<DateTimeOffset> runs = [with(capacity: Checked)];
        var at = from;
        while (runs.Count < Checked && Next(cron, timezone, at) is { } next)
        {
            runs.Add(next);
            at = next;
        }
        if (runs.Count == 0) throw Invalid("cron", "The schedule never runs");
        for (var i = 1; i < runs.Count; i++)
            if (runs[i] - runs[i - 1] < TimeSpan.FromMinutes(MinIntervalMinutes))
                throw Invalid("cron", $"Runs must be at least {MinIntervalMinutes} minutes apart");
    }

    private static (CronExpression Expression, TimeZoneInfo Zone) Parse(string cron, string timezone)
    {
        CronExpression expression;
        try { expression = CronExpression.Parse(cron.Trim()); }
        catch (CronFormatException e) { throw Invalid("cron", e.Message); }
        try { return (expression, TimeZoneInfo.FindSystemTimeZoneById(timezone.Trim().Length == 0 ? "UTC" : timezone.Trim())); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
        {
            throw Invalid("timezone", $"Unknown time zone {timezone}");
        }
    }

    private static ValidationException Invalid(string field, string message) => new(new Dictionary<string, string> { [field] = message });
}
