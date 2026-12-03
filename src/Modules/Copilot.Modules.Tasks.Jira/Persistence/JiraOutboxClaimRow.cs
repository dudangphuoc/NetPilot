namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraOutboxClaimRow(Guid Id, Guid WorkspaceId, Guid ItemId, int Version, int Attempts);
