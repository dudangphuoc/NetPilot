using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Webhooks;

[Access(AccessKind.Anonymous)]
public sealed record ReceiveGlobalJiraWebhookCommand(Guid GlobalConnectionId, byte[] Body, string? Signature) : ICommand<int>
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("GlobalConnectionId = ").Append(GlobalConnectionId).Append(", Bytes = ").Append(Body.Length);
        return true;
    }
}

public sealed class ReceiveGlobalJiraWebhookCommandHandler(IWriteSession db, SecretBox box, IClock clock)
    : ICommandHandler<ReceiveGlobalJiraWebhookCommand, int>
{
    public async ValueTask<int> Handle(ReceiveGlobalJiraWebhookCommand c, CancellationToken ct)
    {
        var global = await db.GlobalGetAsync(c.GlobalConnectionId, ct);
        if (global is null || c.Body.Length > ReceiveJiraWebhookCommandHandler.MaxBytes
            || !JiraSignature.Verify(box.Open(global.WebhookSecret, global.KeyVersion, GlobalIntegrations.OwnerId), c.Body, c.Signature))
            throw new UnauthenticatedException("TASKS_JIRA_WEBHOOK_SIGNATURE", "The webhook signature does not match");
        if (JiraWebhookEvent.Parse(c.Body) is not { ProjectKey.Length: > 0 } e) return 0;
        var targets = await db.GlobalWebhookTargetsAsync(global.Id, e.ProjectKey, ct);
        var now = clock.UtcNow;
        foreach (var t in targets) await db.EnqueueInboxAsync(Ids.New(), t.WorkspaceId, t.Id, e.IssueId, e.Event, now, e.Updated, ct);
        return targets.Count;
    }
}
