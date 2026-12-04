using System.Globalization;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraQuery
{
    private static readonly TimeSpan Margin = TimeSpan.FromMinutes(1);

    public static string Since(string jql, DateTimeOffset? cursor, TimeZoneInfo accountZone)
    {
        const string order = " ORDER BY updated ASC";
        if (cursor is not { } at) return $"({jql}){order}";
        var from = TimeZoneInfo.ConvertTime(at - Margin, accountZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return $"({jql}) AND updated >= \"{from}\"{order}";
    }
}
