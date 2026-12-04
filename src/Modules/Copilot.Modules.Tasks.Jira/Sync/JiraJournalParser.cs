using System.Text.Json;
using Copilot.Modules.Tasks.Jira.Client;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraJournalParser
{
    public static JiraJournal? Parse(JsonElement fields)
    {
        if (JiraIssueParser.Obj(fields, "comment") is not { } c || JiraIssueParser.Obj(fields, "worklog") is not { } w) return null;
        var comments = Comments(c, "comments");
        var worklogs = Worklogs(w, "worklogs");
        return new JiraJournal(comments, comments.Count >= Total(c), worklogs, worklogs.Count >= Total(w));
    }

    public static List<JiraComment> Comments(JsonElement page, string name) =>
        [.. Items(page, name).Select(Comment).OfType<JiraComment>()];

    public static List<JiraWorklog> Worklogs(JsonElement page, string name) =>
        [.. Items(page, name).Select(Worklog).OfType<JiraWorklog>()];

    public static int Total(JsonElement page) =>
        page.TryGetProperty("total", out var t) && t.ValueKind == JsonValueKind.Number && t.TryGetInt32(out var n) ? n : 0;

    private static IEnumerable<JsonElement> Items(JsonElement page, string name) =>
        page.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : [];

    private static JiraComment? Comment(JsonElement c) =>
        JiraIssueParser.Text(c, "id") is { Length: > 0 } id && JiraIssueParser.ParseTime(JiraIssueParser.Text(c, "created")) is { } at
            ? new JiraComment(id, JiraIssueParser.Person(JiraIssueParser.Obj(c, "author")),
                c.TryGetProperty("body", out var body) ? JiraAdf.ToMarkdown(body) : "", at,
                JiraIssueParser.ParseTime(JiraIssueParser.Text(c, "updated")) ?? at)
            : null;

    private static JiraWorklog? Worklog(JsonElement w) =>
        JiraIssueParser.Text(w, "id") is { Length: > 0 } id && JiraIssueParser.ParseTime(JiraIssueParser.Text(w, "started")) is { } at
            && w.TryGetProperty("timeSpentSeconds", out var s) && s.ValueKind == JsonValueKind.Number && s.TryGetInt32(out var seconds)
            ? new JiraWorklog(id, JiraIssueParser.Person(JiraIssueParser.Obj(w, "author")), seconds, at,
                w.TryGetProperty("comment", out var note) ? JiraAdf.ToMarkdown(note) : "")
            : null;
}
