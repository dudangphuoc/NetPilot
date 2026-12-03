using System.Text.Json;
using Copilot.Modules.Tasks.Jira.Sync;

namespace Copilot.Modules.Tasks.Jira.Webhooks;

public sealed record JiraWebhookEvent(string IssueId, string Event, DateTimeOffset? Updated, string ProjectKey)
{
    public static JiraWebhookEvent? Parse(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var name = root.TryGetProperty("webhookEvent", out var ev) && ev.ValueKind == JsonValueKind.String ? ev.GetString() ?? "" : "";
            var id = root.TryGetProperty("issue", out var issue) && issue.ValueKind == JsonValueKind.Object && issue.TryGetProperty("id", out var i) ? i.ToString() : "";
            if (!name.StartsWith("jira:issue_", StringComparison.Ordinal) || id.Length is 0 or > 40) return null;
            var fields = issue.TryGetProperty("fields", out var f) && f.ValueKind == JsonValueKind.Object ? f : default;
            var project = fields.ValueKind == JsonValueKind.Object && fields.TryGetProperty("project", out var p) && p.ValueKind == JsonValueKind.Object
                && p.TryGetProperty("key", out var k) && k.ValueKind == JsonValueKind.String ? k.GetString() ?? "" : "";
            var updated = fields.ValueKind == JsonValueKind.Object ? JiraIssueParser.ParseTime(JiraIssueParser.Text(fields, "updated")) : null;
            return new(id, name[..Math.Min(name.Length, 60)], updated, project.Length <= 20 ? project : "");
        }
        catch (JsonException) { return null; }
    }
}
