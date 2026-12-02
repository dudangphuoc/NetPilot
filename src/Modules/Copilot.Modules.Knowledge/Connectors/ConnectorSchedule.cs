using Copilot.Cqrs;
using Cronos;

namespace Copilot.Modules.Knowledge.Connectors;

public static class ConnectorSchedule
{
    private const int Checked = 10;

    public static DateTime? Next(string cron, string timezone, DateTime utc)
    {
        if (cron.Trim().Length == 0) return null;
        var (expression, zone) = Parse(cron, timezone);
        return expression.GetNextOccurrence(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
    }

    public static DateTimeOffset? NextOffset(string cron, string timezone, DateTimeOffset utc) =>
        Next(cron, timezone, utc.UtcDateTime) is { } next ? new DateTimeOffset(next, TimeSpan.Zero) : null;

    public static List<DateTimeOffset> Preview(string cron, string timezone, DateTimeOffset from, int count)
    {
        List<DateTimeOffset> runs = [with(capacity: count)];
        var at = from;
        while (runs.Count < count && NextOffset(cron, timezone, at) is { } next)
        {
            runs.Add(next);
            at = next;
        }
        return runs;
    }

    public static void Validate(string cron, string timezone, DateTimeOffset from, int minIntervalMinutes)
    {
        if (cron.Trim().Length == 0)
        {
            Zone(timezone);
            return;
        }
        var runs = Preview(cron, timezone, from, Checked);
        for (var i = 1; i < runs.Count; i++)
            if (runs[i] - runs[i - 1] < TimeSpan.FromMinutes(minIntervalMinutes))
                throw new InvalidArgumentException("KNOWLEDGE_CONNECTOR_CRON", $"cron: runs must be at least {minIntervalMinutes} minutes apart");
        if (runs.Count == 0) throw new InvalidArgumentException("KNOWLEDGE_CONNECTOR_CRON", "cron: the schedule never runs");
    }

    private static (CronExpression Expression, TimeZoneInfo Zone) Parse(string cron, string timezone)
    {
        CronExpression expression;
        try { expression = CronExpression.Parse(cron.Trim()); }
        catch (CronFormatException e) { throw new InvalidArgumentException("KNOWLEDGE_CONNECTOR_CRON", "cron: " + e.Message); }
        return (expression, Zone(timezone));
    }

    private static TimeZoneInfo Zone(string timezone)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(timezone.Trim().Length == 0 ? "UTC" : timezone.Trim()); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
        {
            throw new InvalidArgumentException("KNOWLEDGE_CONNECTOR_CRON", $"timezone: unknown time zone {timezone}");
        }
    }
}
