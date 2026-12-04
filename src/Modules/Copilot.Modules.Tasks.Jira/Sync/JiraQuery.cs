using System.Globalization;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraQuery
{
    private static readonly TimeSpan Margin = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan UnknownZoneMargin = TimeSpan.FromHours(14);

    public static string Keys(IEnumerable<string> keys) => $"key in ({string.Join(", ", keys)})";

    public static string Since(string jql, DateTimeOffset? cursor, TimeZoneInfo? accountZone)
    {
        const string order = " ORDER BY updated ASC";
        if (cursor is not { } at) return $"({jql}){order}";
        var local = accountZone is null ? (at - Margin - UnknownZoneMargin).ToUniversalTime() : TimeZoneInfo.ConvertTime(at - Margin, accountZone);
        var from = local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return $"({jql}) AND updated >= \"{from}\"{order}";
    }
}
