using Copilot.Cqrs;
using Cronos;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraSchedule
{
    public const string DefaultCron = "*/5 * * * *";
    public const int DefaultPollMinutes = 2;
    public const int WebhookPollMinutes = 15;
    private const int Checked = 10;

    public static DateTimeOffset NextRun(string cron, string timezone, int pollMinutes, DateTimeOffset utc)
    {
        var poll = utc.AddMinutes(Math.Clamp(pollMinutes, 1, 60));
        return Next(cron, timezone, utc) is { } next && next < poll ? next : poll;
    }


    public static DateTimeOffset? Next(string cron, string timezone, DateTimeOffset utc)
    {
        var (expression, zone) = Parse(cron, timezone);
        return expression.GetNextOccurrence(utc.UtcDateTime, zone) is { } next ? new DateTimeOffset(next, TimeSpan.Zero) : null;
    }

    public static void Validate(string cron, string timezone, DateTimeOffset from, int minIntervalMinutes)
    {
        List<DateTimeOffset> runs = [with(capacity: Checked)];
        var at = from;
        while (runs.Count < Checked && Next(cron, timezone, at) is { } next)
        {
            runs.Add(next);
            at = next;
        }
        if (runs.Count == 0) throw Invalid("cron: the schedule never runs");
        for (var i = 1; i < runs.Count; i++)
            if (runs[i] - runs[i - 1] < TimeSpan.FromMinutes(minIntervalMinutes))
                throw Invalid($"cron: runs must be at least {minIntervalMinutes} minutes apart");
    }

    private static (CronExpression Expression, TimeZoneInfo Zone) Parse(string cron, string timezone)
    {
        CronExpression expression;
        try { expression = CronExpression.Parse(cron.Trim()); }
        catch (CronFormatException e) { throw Invalid("cron: " + e.Message); }
        try { return (expression, TimeZoneInfo.FindSystemTimeZoneById(timezone.Trim().Length == 0 ? "UTC" : timezone.Trim())); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
        {
            throw Invalid($"timezone: unknown time zone {timezone}");
        }
    }

    private static InvalidArgumentException Invalid(string message) => new("TASKS_JIRA_CRON", message);
}
