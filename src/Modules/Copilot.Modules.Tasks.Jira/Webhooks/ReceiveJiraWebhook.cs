using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;
using Microsoft.Extensions.Logging;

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

public sealed class ReceiveJiraWebhookCommandHandler(IWriteSession db, SecretBox box, IClock clock, ILogger<ReceiveJiraWebhookCommandHandler> log)
    : ICommandHandler<ReceiveJiraWebhookCommand, bool>
{
    public const int MaxBytes = 1024 * 1024;

    public async ValueTask<bool> Handle(ReceiveJiraWebhookCommand c, CancellationToken ct)
    {
        var connection = await db.GetWebhookConnectionAsync(c.ConnectionId, ct);
        if (connection is null || c.Body.Length > MaxBytes
            || !JiraSignature.Verify(box.Open(connection.WebhookSecret, connection.WebhookKeyVersion, GlobalIntegrations.OwnerId), c.Body, c.Signature))
            throw new UnauthenticatedException("TASKS_JIRA_WEBHOOK_SIGNATURE", "The webhook signature does not match");
        log.LogWarning("deprecated webhook route /hooks/jira/{Connection}: register /hooks/jira/global/{Global} in Jira", connection.Id,
            connection.GlobalConnectionId);
        if (JiraWebhookEvent.Parse(c.Body) is not { } e) return false;
        await db.EnqueueInboxAsync(Ids.New(), connection.WorkspaceId, connection.Id, e.IssueId, e.Event, clock.UtcNow, e.Updated, ct);
        return true;
    }
}
