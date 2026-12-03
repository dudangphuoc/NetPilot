using System.Globalization;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraQuery
{
    private static readonly TimeSpan Margin = TimeSpan.FromDays(1);

    public static string Since(string jql, DateTimeOffset? cursor)
    {
        const string order = " ORDER BY updated ASC";
        if (cursor is not { } at) return $"({jql}){order}";
        var from = (at - Margin).UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return $"({jql}) AND updated >= \"{from}\"{order}";
    }
}
