using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.Jira.Client;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraRemoteFields
{
    public static JsonObject Build(IReadOnlyDictionary<string, string?> local, IEnumerable<string> fields, string storyPointField)
    {
        var body = new JsonObject();
        foreach (var field in fields)
        {
            var v = local.GetValueOrDefault(field);
            switch (field)
            {
                case JiraField.Title: body["summary"] = v; break;
                case JiraField.Description: body["description"] = JiraAdf.FromMarkdown(v ?? ""); break;
                case JiraField.Assignee: body["assignee"] = v is null ? null : new JsonObject { ["accountId"] = v }; break;
                case JiraField.Priority: body["priority"] = v is null ? null : new JsonObject { ["name"] = v }; break;
                case JiraField.Due: body["duedate"] = v; break;
                case JiraField.Estimate when JiraValues.ParseEstimate(v) is { } s: body["timetracking"] = new JsonObject { ["originalEstimate"] = $"{(s + 59L) / 60}m" }; break;
                case JiraField.StoryPoints when storyPointField.Length > 0: body[storyPointField] = JiraValues.ParsePoints(v); break;
                case JiraField.Labels: body["labels"] = new JsonArray([.. JiraValues.ParseLabels(v).Select(l => (JsonNode?)l.Replace(' ', '_'))]); break;
            }
        }
        return body;
    }

    public static JsonObject ForCreate(IReadOnlyDictionary<string, string?> local, string projectKey, string issueType, string storyPointField)
    {
        var body = Build(local, JiraField.All.Where(f => f != JiraField.Status && (local.GetValueOrDefault(f) is not null || f == JiraField.Title)), storyPointField);
        body["project"] = new JsonObject { ["key"] = projectKey };
        body["issuetype"] = new JsonObject { ["name"] = issueType };
        return body;
    }
}
