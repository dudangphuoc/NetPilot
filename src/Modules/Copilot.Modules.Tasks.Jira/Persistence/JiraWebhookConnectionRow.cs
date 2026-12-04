namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraWebhookConnectionRow(Guid Id, Guid WorkspaceId, Guid GlobalConnectionId, byte[] WebhookSecret, int WebhookKeyVersion);
