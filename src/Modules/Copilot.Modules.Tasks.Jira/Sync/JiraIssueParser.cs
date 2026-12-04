using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Client;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static partial class JiraIssueParser
{
    public static JiraIssue Parse(JsonElement issue, string storyPointField)
    {
        var id = Text(issue, "id") ?? throw Bad("issue without id");
        var key = Text(issue, "key") ?? throw Bad($"issue {id} without key");
        var f = issue.TryGetProperty("fields", out var fields) && fields.ValueKind == JsonValueKind.Object ? fields : throw Bad($"issue {key} without fields");
        var status = Obj(f, "status");
        var assignee = Person(Obj(f, "assignee"));
        Dictionary<string, string?> values = new(StringComparer.Ordinal)
        {
            [JiraField.Title] = JiraValues.Title(Text(f, "summary"), key),
            [JiraField.Description] = JiraValues.Description(f.TryGetProperty("description", out var d) ? JiraAdf.ToMarkdown(d) : ""),
            [JiraField.Status] = JiraValues.Status(status is { } s ? Text(s, "name") : null),
            [JiraField.Assignee] = assignee?.AccountId,
            [JiraField.Priority] = JiraValues.Priority(Obj(f, "priority") is { } p ? Text(p, "name") : null),
            [JiraField.Due] = JiraValues.Due(JiraValues.ParseDue(Text(f, "duedate"))),
            [JiraField.Estimate] = JiraValues.Estimate(Number(f, "timeoriginalestimate") is { } e ? (long)e : null),
            [JiraField.StoryPoints] = storyPointField.Length > 0 ? JiraValues.Points(Number(f, storyPointField)) : null,
            [JiraField.Labels] = JiraValues.Labels(f.TryGetProperty("labels", out var l) && l.ValueKind == JsonValueKind.Array
                ? l.EnumerateArray().Select(x => x.GetString() ?? "") : []),
        };
        var project = Obj(f, "project");
        return new JiraIssue(id, key, project is { } pk ? Text(pk, "key") ?? "" : "", project is { } pn ? Text(pn, "name") ?? "" : "",
            Time(f, "created"), Time(f, "updated"), Category(status), assignee, Person(Obj(f, "reporter")), values)
        {
            Journal = JiraJournalParser.Parse(f),
            Attachments = Attachments(f),
            ParentId = Obj(f, "parent") is { } parent ? Text(parent, "id") : null,
            DescriptionAdf = d.ValueKind == JsonValueKind.Object ? d.Clone() : null,
        };
    }

    private static List<JiraAttachment> Attachments(JsonElement f) =>
        f.TryGetProperty("attachment", out var list) && list.ValueKind == JsonValueKind.Array
            ? [.. list.EnumerateArray()
                .Where(a => a.ValueKind == JsonValueKind.Object && Text(a, "id") is { Length: > 0 } && Text(a, "filename") is { Length: > 0 })
                .Select(a => new JiraAttachment(Text(a, "id")!, Text(a, "filename")!, Text(a, "mimeType") ?? "application/octet-stream",
                    Number(a, "size") is { } size ? (long)size : 0))]
            : [];

    private static string Category(JsonElement? status) => CategoryOf(status is { } s && Obj(s, "statusCategory") is { } c ? Text(c, "key") : null);

    internal static string CategoryOf(string? key) =>
        key switch
        {
            "done" => "done",
            "indeterminate" => "in_progress",
            _ => "todo",
        };

    internal static JiraPerson? Person(JsonElement? node) =>
        node is { } n && Text(n, "accountId") is { Length: > 0 } account ? new JiraPerson(account, Text(n, "displayName") ?? account, Text(n, "emailAddress")) : null;

    private static DateTimeOffset Time(JsonElement f, string name) => ParseTime(Text(f, name)) ?? throw Bad($"field {name} is not a time");

    internal static DateTimeOffset? ParseTime(string? text) =>
        text is { } t && DateTimeOffset.TryParse(Offset().Replace(t, "$1:$2"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)
            ? at.ToUniversalTime()
            : null;

    internal static JsonElement? Obj(JsonElement node, string name) =>
        node.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Object ? v : null;

    internal static string? Text(JsonElement node, string name) =>
        node.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static decimal? Number(JsonElement node, string name) =>
        node.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var n) ? n : null;

    private static UnavailableException Bad(string what) => new("TASKS_JIRA_PAYLOAD", $"Jira sent an unexpected {what}");

    [GeneratedRegex(@"([+-][0-9]{2})([0-9]{2})$")]
    private static partial Regex Offset();
}
