using System.Text;
using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Webhooks;

[Access(AccessKind.Anonymous)]
public sealed record ReceiveJiraWebhookCommand(Guid ConnectionId, byte[] Body, string? Signature) : ICommand<bool>
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("ConnectionId = ").Append(ConnectionId).Append(", Bytes = ").Append(Body.Length);
        return true;
    }
}

public sealed class ReceiveJiraWebhookCommandHandler(IWriteSession db, TaskPolicies policies, SecretBox box, IClock clock)
    : ICommandHandler<ReceiveJiraWebhookCommand, bool>
{
    public const int MaxBytes = 1024 * 1024;

    public async ValueTask<bool> Handle(ReceiveJiraWebhookCommand c, CancellationToken ct)
    {
        var connection = await db.GetWebhookConnectionAsync(c.ConnectionId, ct);
        if (connection is not { WebhookSecret: { } secret, WebhookKeyVersion: { } version } || c.Body.Length > MaxBytes
            || !JiraSignature.Verify(box.Open(secret, version, connection.Id), c.Body, c.Signature))
            throw new UnauthenticatedException("TASKS_JIRA_WEBHOOK_SIGNATURE", "The webhook signature does not match");
        await policies.RequireEnabledAsync(connection.WorkspaceId, TaskFeatures.Jira, ct);
        if (Parse(c.Body) is not { } e) return false;
        await db.EnqueueInboxAsync(Ids.New(), connection.WorkspaceId, connection.Id, e.IssueId, e.Event, clock.UtcNow, e.Updated, ct);
        return true;
    }

    private static (string IssueId, string Event, DateTimeOffset? Updated)? Parse(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var name = root.TryGetProperty("webhookEvent", out var ev) && ev.ValueKind == JsonValueKind.String ? ev.GetString() ?? "" : "";
            var id = root.TryGetProperty("issue", out var issue) && issue.ValueKind == JsonValueKind.Object && issue.TryGetProperty("id", out var i) ? i.ToString() : "";
            return name.StartsWith("jira:issue_", StringComparison.Ordinal) && id.Length is > 0 and <= 40
                ? (id, name[..Math.Min(name.Length, 60)], Updated(issue))
                : null;
        }
        catch (JsonException) { return null; }
    }

    private static DateTimeOffset? Updated(JsonElement issue) =>
        issue.TryGetProperty("fields", out var fields) && fields.ValueKind == JsonValueKind.Object
            ? JiraIssueParser.ParseTime(JiraIssueParser.Text(fields, "updated"))
            : null;
}
