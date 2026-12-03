namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraWebhookConnectionRow(Guid Id, Guid WorkspaceId, byte[]? WebhookSecret, int? WebhookKeyVersion);
