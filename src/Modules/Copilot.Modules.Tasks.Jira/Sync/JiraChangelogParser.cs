using System.Text.Json;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraChangelogParser
{
    public static List<JiraStatusChange> StatusChanges(JsonElement page, string name)
    {
        List<JiraStatusChange> changes = [];
        if (!page.TryGetProperty(name, out var list) || list.ValueKind != JsonValueKind.Array) return changes;
        foreach (var history in list.EnumerateArray())
        {
            if (JiraIssueParser.ParseTime(JiraIssueParser.Text(history, "created")) is not { } at) continue;
            if (!history.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) continue;
            foreach (var item in items.EnumerateArray())
                if (JiraIssueParser.Text(item, "field") == "status" && JiraIssueParser.Text(item, "toString") is { Length: > 0 } to)
                    changes.Add(new JiraStatusChange(at, JiraIssueParser.Text(item, "fromString"), to));
        }
        return changes;
    }

    public static Dictionary<string, string> Categories(JsonElement statuses)
    {
        Dictionary<string, string> map = new(StringComparer.OrdinalIgnoreCase);
        if (statuses.ValueKind != JsonValueKind.Array) return map;
        foreach (var s in statuses.EnumerateArray())
            if (JiraIssueParser.Text(s, "name") is { Length: > 0 } name)
                map.TryAdd(name, JiraIssueParser.CategoryOf(JiraIssueParser.Obj(s, "statusCategory") is { } c ? JiraIssueParser.Text(c, "key") : null));
        return map;
    }
}
